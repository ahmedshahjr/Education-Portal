using System.Globalization;
using System.Text.Json;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Households.Common;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Application.Common.Identity;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.StudentImport.Commands.CommitStudentImport;

/// <summary>
/// Creates every student of an Excel file in one transaction (EDP-32, step 3 of the wizard): the person, the admission
/// form, campus membership and the initial class enrolment. The file is checked again before anything is saved; if any
/// row has an error, nothing is saved. Needs the Students module and the Create right, and the campus. Audited with the
/// batch id and counts only (SEC-LOG-03), never a cell's content.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Create)]
public record CommitStudentImportCommand
{
    public Guid CampusId { get; init; }

    /// <summary>The .xlsx file, read into memory by the controller.</summary>
    public byte[] Content { get; init; } = [];
}

public class CommitStudentImportCommandValidator : AbstractValidator<CommitStudentImportCommand>
{
    public CommitStudentImportCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Content).NotEmpty()
            .Must(content => content.Length <= StudentImportColumns.MaximumFileBytes)
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentImportFileTooLarge, StudentImportColumns.MaximumFileBytes / (1024 * 1024)));
    }
}

public class CommitStudentImportCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IStudentWorkbook _workbook;
    private readonly IFieldEncryptor _encryptor;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;
    private readonly SiblingHouseholdFinder _siblings;

    public CommitStudentImportCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IStudentWorkbook workbook,
        IFieldEncryptor encryptor,
        ISecurityAuditLog auditLog,
        TimeProvider timeProvider,
        SiblingHouseholdFinder siblings)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _workbook = workbook;
        _encryptor = encryptor;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
        _siblings = siblings;
    }

    /// <summary>A new household code for siblings of one file: "IMP-" and twelve random hex digits, unique in practice.</summary>
    private static string NewHouseholdCode() => "IMP-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();

    public async Task<StudentImportCommitDto> Handle(CommitStudentImportCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campusId, DataLockSection.StudentsJoining, DataLockRules.Today(_timeProvider), cancellationToken);

        var rows = _workbook.ReadRows(request.Content);
        var plan = await StudentImportPlanner.PlanAsync(_context, schoolId, campusId, rows, _timeProvider, cancellationToken);
        if (plan.Errors.Count > 0)
        {
            // Nothing student-related is saved. The refused attempt is kept in the history with its error report, so the
            // errors can be downloaded after the response.
            _context.StudentImportBatches.Add(StudentImportBatch.Record(
                schoolId, campusId, plan.TotalRows, 0, plan.Errors.Count, StudentImportOutcome.Refused,
                JsonSerializer.Serialize(plan.Errors)));
            await _context.SaveChangesAsync(cancellationToken);

            // The message says how many rows to fix. The preview lists each error.
            var rowsWithErrors = plan.Errors.Select(e => e.RowNumber).Distinct().Count();
            throw new ValidationException([new ValidationFailure(StudentImportColumns.Class, string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentImportNothingSaved, rowsWithErrors))]);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var people = new List<(PlannedStudent Planned, UserDetails Person, StudentProfile Profile)>();
        var householdsLinked = 0;
        var unmatched = new List<(string GuardianPhone, StudentProfile Profile)>();
        foreach (var planned in plan.Students)
        {
            var a = planned.Admission;
            var person = UserDetails.Create(schoolId, a.FirstName, a.MiddleName, a.LastName, UserType.Student, a.Phone);
            var profile = StudentProfile.Create(
                person,
                new StudentAdmissionDetails(a.DateOfBirth, a.Gender, a.FatherName, a.Nationality, a.Address, a.City, a.ClassApplied, a.PreviousSchool, a.GuardianPhone, a.AdmissionDate),
                today);

            // A sibling of this school with the same guardian phone brings the child into its household, as the admission form
            // does (EDP-31). Households saved before this import are matched here. Siblings in the same file that match none
            // are grouped into one new household after the people are saved (see below).
            var siblingHouseholds = await _siblings.MatchingHouseholdIdsAsync(a.GuardianPhone, excludeProfileId: null, cancellationToken);
            if (siblingHouseholds is [var householdId])
            {
                var household = await _context.Households.FirstAsync(h => h.Id == householdId, cancellationToken);
                profile.AssignToHousehold(household, SiblingHouseholdFinder.AutoLinkReason);
                householdsLinked++;
            }
            else if (siblingHouseholds.Count == 0)
            {
                unmatched.Add((a.GuardianPhone, profile));
            }

            if (planned.Identity is { } identity)
            {
                profile.RecordIdentityDocument(identity.Type, await _encryptor.EncryptAsync(identity.Number, cancellationToken), IdentityNumberMask.Mask(identity.Number));
            }

            people.Add((planned, person, profile));
        }

        return await _context.ExecuteInTransactionAsync(async token =>
        {
            // Two saves in one transaction: the first gives each person its id, which the campus and enrolment rows need.
            _context.UserDetails.AddRange(people.Select(p => p.Person));
            _context.StudentProfiles.AddRange(people.Select(p => p.Profile));
            await _context.SaveChangesAsync(token);

            // Each child takes a seat of the class in this same transaction, so a later import sees the seats left (EDP-32).
            var offeringIds = people.Select(p => p.Planned.ClassOfferingId).Distinct().ToList();
            var offerings = await _context.ClassOfferings.Where(o => offeringIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, token);

            foreach (var (planned, person, _) in people)
            {
                _context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campusId));
                offerings[planned.ClassOfferingId].ReserveSeat();
                _context.Enrolments.Add(Enrolment.Create(schoolId, person.Id, planned.ClassOfferingId));
            }

            // Two or more new students of this file with the same guardian phone are siblings: they get one new household,
            // saved first so that each student can point at its id (EDP-31). A phone with one new student gets none.
            foreach (var siblings in unmatched.GroupBy(u => u.GuardianPhone).Where(g => g.Count() >= 2))
            {
                var household = Household.Create(schoolId, NewHouseholdCode());
                _context.Households.Add(household);
                await _context.SaveChangesAsync(token);

                foreach (var member in siblings)
                {
                    member.Profile.AssignToHousehold(household, SiblingHouseholdFinder.AutoLinkReason);
                    householdsLinked++;
                }

                await _context.SaveChangesAsync(token);
            }

            var batch = StudentImportBatch.Record(schoolId, campusId, plan.TotalRows, people.Count, 0, StudentImportOutcome.Imported, null);
            _context.StudentImportBatches.Add(batch);
            await _context.SaveChangesAsync(token);

            await _auditLog.WriteAsync(
                SecurityAuditEventType.UserDetailsCreated,
                SecurityAuditOutcome.Success,
                targetType: "StudentImport",
                targetId: batch.PublicId.ToString("D", CultureInfo.InvariantCulture));

            return new StudentImportCommitDto(batch.PublicId, people.Count, householdsLinked, people.Count);
        }, cancellationToken);
    }
}
