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
    private readonly ICampusAccess _campusAccess;

    public GetHouseholdProfileQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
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
            select new { person.Id, person.PublicId, person.FirstName, person.LastName, profile.ClassApplied, profile.Status })
            .ToListAsync(cancellationToken);

        var studentIds = students.Select(s => s.Id).ToList();

        // Each student's current class level (from the active enrolment) and the campuses they belong to that the user may see.
        var levels = await (
            from enrolment in _context.Enrolments.AsNoTracking()
            where studentIds.Contains(enrolment.StudentUserDetailsId) && enrolment.Status == EnrolmentStatus.Active
            join offering in _context.ClassOfferings.AsNoTracking() on enrolment.ClassOfferingId equals offering.Id
            select new { enrolment.StudentUserDetailsId, offering.Level })
            .ToListAsync(cancellationToken);
        var levelByStudent = levels.GroupBy(l => l.StudentUserDetailsId).ToDictionary(g => g.Key, g => (ClassLevel?)g.First().Level);

        // Each student's section from the class roster (the section they are in).
        var sections = await (
            from roster in _context.SectionStudents.AsNoTracking()
            where studentIds.Contains(roster.StudentUserDetailsId)
            join section in _context.Sections.AsNoTracking() on roster.SectionId equals section.Id
            select new { roster.StudentUserDetailsId, section.Name })
            .ToListAsync(cancellationToken);
        var sectionByStudent = sections.GroupBy(s => s.StudentUserDetailsId).ToDictionary(g => g.Key, g => g.First().Name);

        var allowedCampuses = await _campusAccess.GetAllowedCampusIdsAsync(cancellationToken);
        var memberships = await (
            from membership in _context.UserCampuses.AsNoTracking()
            where studentIds.Contains(membership.UserDetailsId)
            join campus in _context.Campuses.AsNoTracking() on membership.CampusId equals campus.Id
            select new { membership.UserDetailsId, membership.CampusId, campus.Name })
            .ToListAsync(cancellationToken);
        var campusesByStudent = memberships
            .Where(m => allowedCampuses is null || allowedCampuses.Contains(m.CampusId))
            .GroupBy(m => m.UserDetailsId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.Name).Order().ToList());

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
            .Select(s => new HouseholdSiblingDto(
                s.PublicId,
                s.FirstName,
                s.LastName,
                s.ClassApplied,
                levelByStudent.TryGetValue(s.Id, out var level) ? level : null,
                sectionByStudent.TryGetValue(s.Id, out var section) ? section : null,
                s.Status,
                campusesByStudent.TryGetValue(s.Id, out var names) ? names : []))
            .ToList();

        return new HouseholdProfileDto(household.PublicId, household.Code, guardians, siblings);
    }
}
