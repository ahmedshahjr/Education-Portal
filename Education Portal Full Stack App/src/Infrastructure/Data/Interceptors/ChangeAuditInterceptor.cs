using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EducationPortal.Infrastructure.Data.Interceptors;

/// <summary>
/// Writes a <see cref="ChangeAuditEntry"/> for every added, changed or removed commercial row (ADR-016): subscriptions
/// and their modules, invoices and payments, add-on requests, the module catalogue and its dependencies, plans and price
/// books. The entries are added to the same save, so the change and its record are committed together or not at all.
/// Use cases need no code for it; a new commercial entity is audited by adding its type to <see cref="AuditedTypes"/>.
/// </summary>
public sealed class ChangeAuditInterceptor : SaveChangesInterceptor
{
    /// <summary>The audited entity types.</summary>
    public static IReadOnlySet<Type> AuditedTypes { get; } = new HashSet<Type>
    {
        typeof(Subscription),
        typeof(FeeInvoice),
        typeof(FeeReceipt),
        typeof(FeeReceiptReversal),
        typeof(LedgerAccount),
        typeof(JournalEntry),
        typeof(HostelOutPass),
        typeof(DualPaymentConflict),
        typeof(JournalLine),
        typeof(Household),
        typeof(StaffClearance),
        typeof(EmployeeLoan),
        typeof(EmployeeLoanInstallment),
        typeof(EmployeeLoanAdjustment),
        typeof(StaffAttendance),
        typeof(StaffSalaryChange),
        typeof(StaffIbanChange),
        typeof(StudentProfile),
        typeof(TenantModule),
        typeof(Invoice),
        typeof(InvoiceLine),
        typeof(Payment),
        typeof(AddOnRequest),
        typeof(PortalModule),
        typeof(ModuleDependency),
        typeof(Plan),
        typeof(PlanModule),
        typeof(PriceBook),
        typeof(PriceBookItem),
        typeof(ParentStudent),
        typeof(AccountRole),
        typeof(UserCampus),
        typeof(Course),
        typeof(Enrolment),
        typeof(Assessment),
        typeof(Score),
        typeof(GradingScale),
        typeof(GradingBand),
        typeof(TimetableSlot),
        typeof(SchoolEvent),
        typeof(SchoolRole),
        typeof(RolePermission),
        typeof(Campus),
        typeof(UserDetails),
        typeof(TransportRoute),
        typeof(RouteStop),
        typeof(Vehicle),
        typeof(StudentTransportAllocation),
    };

    // Kept by the auditable-entity interceptor already; recording them again in every entry adds nothing.
    private static readonly HashSet<string> IgnoredProperties = new(StringComparer.Ordinal)
    {
        nameof(BaseEntity.Id),
        nameof(BaseAuditableEntity.Created),
        nameof(BaseAuditableEntity.CreatedBy),
        nameof(BaseAuditableEntity.LastModified),
        nameof(BaseAuditableEntity.LastModifiedBy),
    };

    /// <summary>
    /// Personal data (ADR-023, SEC-PII-02): the history says that these changed, never what they were or are. Names and
    /// phone numbers of people are kept out of the audit values.
    /// </summary>
    private static readonly IReadOnlySet<string> PersonalDataProperties = new HashSet<string>(StringComparer.Ordinal)
    {
        nameof(UserDetails.FirstName),
        nameof(UserDetails.MiddleName),
        nameof(UserDetails.LastName),
        nameof(UserDetails.Phone),
    };

    /// <summary>The text that stands in for a hidden personal value.</summary>
    public const string HiddenValue = "(hidden)";

    private readonly IUser _user;
    private readonly TimeProvider _timeProvider;

    public ChangeAuditInterceptor(IUser user, TimeProvider timeProvider)
    {
        _user = user;
        _timeProvider = timeProvider;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        AddEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        AddEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AddEntries(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var changed = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && AuditedTypes.Contains(e.Metadata.ClrType))
            .ToList();

        if (changed.Count == 0)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        var actor = _user.Id;
        var traceId = Activity.Current?.TraceId.ToString();

        foreach (var entry in changed)
        {
            var changes = Describe(entry);
            if (changes.Count == 0)
            {
                continue;
            }

            context.Add(new ChangeAuditEntry
            {
                OccurredAt = now,
                ActorUserId = actor,
                SchoolId = entry.Metadata.FindProperty("SchoolId") is null ? null : (int?)entry.Property("SchoolId").CurrentValue,
                EntityType = entry.Metadata.ClrType.Name,
                EntityId = ((BaseEntity)entry.Entity).PublicId,
                Action = entry.State switch
                {
                    EntityState.Added => ChangeAuditAction.Added,
                    EntityState.Deleted => ChangeAuditAction.Removed,
                    _ => ChangeAuditAction.Modified,
                },
                Changes = JsonSerializer.Serialize(changes),
                TraceId = traceId,
            });
        }
    }

    /// <summary>The changed values of one row: every value when added or removed, the changed ones when modified.</summary>
    /// <summary>
    /// Personal data that the history never records as values: a person's names and phone numbers (SEC-PII-02), and the reason
    /// text of a hostel out-pass (EDP-89), which says why a child left the school. The history says that the field changed only.
    /// </summary>
    private static bool IsPersonalData(EntityEntry entry, string name) =>
        entry.Entity is UserDetails && PersonalDataProperties.Contains(name)
        // The reason of a staff loan is free text about a person's money troubles (EDP-58).
        || entry.Entity is EmployeeLoan && name == nameof(EmployeeLoan.Reason)
        || entry.Entity is EmployeeLoanAdjustment && name == nameof(EmployeeLoanAdjustment.Note)
        // Attendance remarks can say why a person was away, for example illness (EDP-56).
        || entry.Entity is StaffAttendance && name == nameof(StaffAttendance.Remarks)
        || entry.Entity is HostelOutPass && name == nameof(HostelOutPass.Reason)
        // Why a late fine was waived is free text about a family (EDP-41).
        || entry.Entity is FeeInvoice && name == nameof(FeeInvoice.LateFineWaivedReason)
        // The encrypted bank account and its hash never enter the history; that it changed does.
        || entry.Entity is StaffIbanChange && name is nameof(StaffIbanChange.IbanEncrypted) or nameof(StaffIbanChange.IbanBlindIndex);

    public static List<PropertyChange> Describe(EntityEntry entry)
    {
        var changes = new List<PropertyChange>();

        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (IgnoredProperties.Contains(name) || property.Metadata.IsShadowProperty())
            {
                continue;
            }

            if (IsPersonalData(entry, name))
            {
                if (entry.State == EntityState.Modified && property.IsModified && !Equals(property.OriginalValue, property.CurrentValue))
                {
                    changes.Add(new PropertyChange(name, HiddenValue, HiddenValue));
                }
                else if (entry.State is EntityState.Added or EntityState.Deleted)
                {
                    changes.Add(new PropertyChange(name, entry.State == EntityState.Deleted ? HiddenValue : null, entry.State == EntityState.Added ? HiddenValue : null));
                }

                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    changes.Add(new PropertyChange(name, null, Format(property.CurrentValue)));
                    break;
                case EntityState.Deleted:
                    changes.Add(new PropertyChange(name, Format(property.OriginalValue), null));
                    break;
                case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                    changes.Add(new PropertyChange(name, Format(property.OriginalValue), Format(property.CurrentValue)));
                    break;
            }
        }

        return changes;
    }

    /// <summary>A value as culture-free text: dates in round-trip ISO 8601 UTC, decimals without trailing zeros, numbers and enums as their invariant text.</summary>
    public static string? Format(object? value) => value switch
    {
        null => null,
        DateTimeOffset date => date.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        DateTime date => date.ToString("O", CultureInfo.InvariantCulture),
        // Without trailing zeros, so 25000 read from a numeric(18,2) column and 25000 computed in code are the same text.
        decimal amount => amount.ToString("0.############################", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    /// <summary>One changed property in an entry's <see cref="ChangeAuditEntry.Changes"/>.</summary>
    public sealed record PropertyChange(
        [property: System.Text.Json.Serialization.JsonPropertyName("property")] string Property,
        [property: System.Text.Json.Serialization.JsonPropertyName("old")] string? Old,
        [property: System.Text.Json.Serialization.JsonPropertyName("new")] string? New);
}
