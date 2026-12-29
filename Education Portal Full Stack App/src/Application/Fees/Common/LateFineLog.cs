using System.Globalization;
using System.Text.Json;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// The late fine history of one invoice (EDP-41), read from its change audit: each time the daily job, a manual run or a waiver
/// changed the fine, with when it happened.
/// </summary>
internal static class LateFineLog
{
    private sealed record Change(string Property, string? Old, string? New);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static async Task<IReadOnlyList<FeeInvoiceDetailLateFine>> ReadAsync(IApplicationDbContext context, Guid invoiceId, CancellationToken cancellationToken)
    {
        var entries = await context.ChangeAuditEntries.AsNoTracking()
            .Where(e => e.EntityType == nameof(FeeInvoice) && e.EntityId == invoiceId && e.Action == ChangeAuditAction.Modified)
            .OrderBy(e => e.OccurredAt).ThenBy(e => e.Id)
            .Select(e => new { e.OccurredAt, e.Changes })
            .ToListAsync(cancellationToken);

        return entries
            .SelectMany(e => JsonSerializer.Deserialize<List<Change>>(e.Changes, Options)!
                .Where(c => c.Property == nameof(FeeInvoice.LateFine))
                .Select(c => new FeeInvoiceDetailLateFine(e.OccurredAt, Amount(c.Old), Amount(c.New))))
            .ToList();
    }

    private static decimal Amount(string? value) => value is null ? 0m : decimal.Parse(value, CultureInfo.InvariantCulture);
}
