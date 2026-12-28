using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Common;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;

/// <summary>
/// One student's overview (EDP-30): the admission form and the enrolments on campuses the user may view. A student with no
/// enrolment on such a campus is 404, so a campus-limited user cannot see another campus's student. Needs the Students
/// module with the View right. The identity number is never returned.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentProfileQuery(Guid Id);

public class GetStudentProfileQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetStudentProfileQueryHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _identityService = identityService;
        _user = user;
    }

    public async Task<StudentProfileDto> Handle(GetStudentProfileQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Students, AccessRight.View, cancellationToken);

        // Looked up through the tenant-filtered query, so another school's student is a 404.
        var row = await _context.StudentProfiles
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.Id)
            .Select(s => new
            {
                s.UserDetailsId,
                Id = s.UserDetails.PublicId,
                s.UserDetails.FirstName,
                s.UserDetails.MiddleName,
                s.UserDetails.LastName,
                s.UserDetails.Phone,
                s.DateOfBirth,
                s.Gender,
                s.FatherName,
                s.Nationality,
                s.Address,
                s.City,
                s.ClassApplied,
                s.PreviousSchool,
                s.GuardianPhone,
                s.AdmissionDate,
                s.Status,
                s.HouseholdId,
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.Id.ToString(), nameof(StudentProfile));

        // A teacher may open only the students on the rosters of their own sections; others are a 404, as for another school.
        var teacherStudentIds = await StudentDirectoryAccess.TeacherRosterStudentIdsAsync(_context, _identityService, _user, cancellationToken);
        if (teacherStudentIds is not null && !teacherStudentIds.Contains(row.UserDetailsId))
        {
            throw new NotFoundException(request.Id.ToString(), nameof(StudentProfile));
        }

        // Every enrolment of the student, so a promotion can name the class it came from. Only the rows on campuses the
        // user may view are returned, and a previous class on another campus is left out.
        var all = await _context.Enrolments
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId && e.StudentUserDetailsId == row.UserDetailsId)
            .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => new { EnrolmentId = e.Id, EnrolmentPublicId = e.PublicId, e.PreviousEnrolmentId, e.Status, o.CampusId, o.Level, o.AcademicYear, o.PublicId })
            .Join(_context.Campuses, x => x.CampusId, c => c.Id, (x, c) => new { x.EnrolmentId, x.EnrolmentPublicId, x.PreviousEnrolmentId, x.Status, x.CampusId, x.Level, x.AcademicYear, x.PublicId, CampusPublicId = c.PublicId })
            .ToListAsync(cancellationToken);

        var visible = all.Where(x => allowed == null || allowed.Contains(x.CampusId)).ToList();
        if (visible.Count == 0 && allowed != null)
        {
            throw new NotFoundException(request.Id.ToString(), nameof(StudentProfile));
        }

        var byId = all.ToDictionary(x => x.EnrolmentId);
        var enrolments = visible
            .OrderByDescending(x => x.AcademicYear)
            .Select(x =>
            {
                var previous = x.PreviousEnrolmentId is { } previousId && byId.TryGetValue(previousId, out var earlier) && (allowed == null || allowed.Contains(earlier.CampusId))
                    ? earlier
                    : null;
                return new StudentEnrolmentDto(x.EnrolmentPublicId, x.PublicId, x.CampusPublicId, x.Level, x.AcademicYear, x.Status, previous?.Level, previous?.AcademicYear);
            })
            .ToList();

        var householdCode = row.HouseholdId is { } householdId
            ? await _context.Households.AsNoTracking().Where(h => h.Id == householdId).Select(h => h.Code).FirstOrDefaultAsync(cancellationToken)
            : null;

        var guardians = await (
            from link in _context.ParentStudents.AsNoTracking()
            where link.StudentUserDetailsId == row.UserDetailsId
            join guardian in _context.UserDetails.AsNoTracking() on link.ParentUserDetailsId equals guardian.Id
            orderby guardian.FirstName, guardian.LastName
            select new StudentGuardianDto(
                guardian.PublicId,
                guardian.FirstName + " " + guardian.LastName,
                guardian.Phone,
                link.HasLegalCustody,
                link.CanCollectStudent,
                link.ReceivesAcademicNotices,
                link.ReceivesFinancialNotices))
            .ToListAsync(cancellationToken);

        var statusHistory = await _context.StudentStatusChanges
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && c.StudentUserDetailsId == row.UserDetailsId)
            .OrderByDescending(c => c.EffectiveDate)
            .ThenByDescending(c => c.Id)
            .Select(c => new StudentStatusHistoryDto(c.From, c.To, c.Reason, c.EffectiveDate))
            .ToListAsync(cancellationToken);

        // The documents of the admission that enrolled this student (EDP-30): the school's checklist, each marked with the day the
        // enquiry received it, or missing. A student who was not admitted through an enquiry has none.
        var enquiryId = await _context.AdmissionEnquiries
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId && e.EnrolledUserDetailsId == row.UserDetailsId)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var documents = new List<StudentDocumentDto>();
        if (enquiryId is { } admittedFrom)
        {
            var checklist = await _context.SchoolDocuments
                .AsNoTracking()
                .Where(d => d.SchoolId == schoolId)
                .OrderByDescending(d => d.IsCritical)
                .ThenBy(d => d.Name)
                .Select(d => new { d.Id, d.Name, d.IsCritical })
                .ToListAsync(cancellationToken);
            var received = (await _context.EnquiryDocuments
                .AsNoTracking()
                .Where(r => r.SchoolId == schoolId && r.EnquiryId == admittedFrom)
                .Select(r => new { r.SchoolDocumentId, r.ReceivedAt })
                .ToListAsync(cancellationToken))
                .GroupBy(r => r.SchoolDocumentId)
                .ToDictionary(g => g.Key, g => (DateTimeOffset?)g.Min(r => r.ReceivedAt));
            documents.AddRange(checklist.Select(d => new StudentDocumentDto(
                d.Name,
                d.IsCritical,
                received.TryGetValue(d.Id, out var at) ? at : null)));
        }

        // The achievements of the student on campuses the user may view (EDP-62): a club's achievement appears here too.
        var achievements = await _context.StudentAchievements
            .AsNoTracking()
            .Join(_context.StudentProfiles, a => a.StudentProfileId, p => p.Id, (a, p) => new { Achievement = a, p.UserDetailsId })
            .Where(x => x.Achievement.SchoolId == schoolId
                && x.UserDetailsId == row.UserDetailsId
                && (allowed == null || allowed.Contains(x.Achievement.CampusId)))
            .OrderByDescending(x => x.Achievement.AchievedOn)
            .Select(x => new StudentAchievementDto(
                x.Achievement.PublicId,
                row.Id,
                row.FirstName + " " + row.LastName,
                _context.Clubs.Where(c => c.Id == x.Achievement.ClubId).Select(c => (Guid?)c.PublicId).FirstOrDefault(),
                x.Achievement.Category,
                x.Achievement.Title,
                x.Achievement.AchievedOn,
                x.Achievement.Remarks))
            .ToListAsync(cancellationToken);

        return new StudentProfileDto(
            row.Id,
            row.FirstName,
            row.MiddleName,
            row.LastName,
            row.Phone,
            row.DateOfBirth,
            row.Gender,
            row.FatherName,
            row.Nationality,
            row.Address,
            row.City,
            row.ClassApplied,
            row.PreviousSchool,
            row.GuardianPhone,
            row.AdmissionDate,
            enrolments,
            row.Status,
            householdCode,
            guardians,
            statusHistory,
            documents,
            achievements);
    }
}
