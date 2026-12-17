using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Queries.GetHouseholdProfile;

/// <summary>
/// One household's profile (EDP-31): every guardian's link to each of its students with the four authority flags, and the
/// students. Another school's household is not found. Needs the Students module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetHouseholdProfileQuery(Guid HouseholdId);

public class GetHouseholdProfileQueryValidator : AbstractValidator<GetHouseholdProfileQuery>
{
    public GetHouseholdProfileQueryValidator()
    {
        RuleFor(q => q.HouseholdId).NotEmpty();
    }
}

public class GetHouseholdProfileQueryHandler
{
    private readonly IApplicationDbContext _context;

    public GetHouseholdProfileQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<HouseholdProfileDto> Handle(GetHouseholdProfileQuery request, CancellationToken cancellationToken)
    {
        var householdId = await _context.Households.ResolveIdAsync(request.HouseholdId, cancellationToken);
        var household = await _context.Households.AsNoTracking().FirstAsync(h => h.Id == householdId, cancellationToken);

        // The students of the household: their person id, name and class.
        var students = await (
            from profile in _context.StudentProfiles.AsNoTracking()
            where profile.HouseholdId == householdId
            join person in _context.UserDetails.AsNoTracking() on profile.UserDetailsId equals person.Id
            orderby person.FirstName, person.LastName
            select new { person.Id, person.PublicId, person.FirstName, person.LastName, profile.ClassApplied })
            .ToListAsync(cancellationToken);

        var studentIds = students.Select(s => s.Id).ToList();

        // Each guardian's link to each student, with the guardian's name and phone.
        var links = await (
            from link in _context.ParentStudents.AsNoTracking()
            where studentIds.Contains(link.StudentUserDetailsId)
            join guardian in _context.UserDetails.AsNoTracking() on link.ParentUserDetailsId equals guardian.Id
            orderby guardian.FirstName, guardian.LastName
            select new
            {
                GuardianPublicId = guardian.PublicId,
                GuardianFirst = guardian.FirstName,
                GuardianLast = guardian.LastName,
                guardian.Phone,
                link.StudentUserDetailsId,
                link.HasLegalCustody,
                link.CanCollectStudent,
                link.ReceivesAcademicNotices,
                link.ReceivesFinancialNotices,
            })
            .ToListAsync(cancellationToken);

        var studentPublicIds = students.ToDictionary(s => s.Id, s => (s.PublicId, s.FirstName, s.LastName));

        var guardians = links
            .Where(l => studentPublicIds.ContainsKey(l.StudentUserDetailsId))
            .Select(l =>
            {
                var (studentPublicId, studentFirst, studentLast) = studentPublicIds[l.StudentUserDetailsId];
                return new HouseholdGuardianDto(
                    l.GuardianPublicId,
                    $"{l.GuardianFirst} {l.GuardianLast}".Trim(),
                    l.Phone,
                    studentPublicId,
                    $"{studentFirst} {studentLast}".Trim(),
                    l.HasLegalCustody,
                    l.CanCollectStudent,
                    l.ReceivesAcademicNotices,
                    l.ReceivesFinancialNotices);
            })
            .ToList();

        var siblings = students
            .Select(s => new HouseholdSiblingDto(s.PublicId, s.FirstName, s.LastName, s.ClassApplied))
            .ToList();

        return new HouseholdProfileDto(household.PublicId, household.Code, guardians, siblings);
    }
}
