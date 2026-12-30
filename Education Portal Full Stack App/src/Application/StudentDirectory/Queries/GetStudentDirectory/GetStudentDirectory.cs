using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Common;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;

/// <summary>
/// The school's students for the directory (EDP-30). A student is listed when enrolled in a class on a campus the user may view.
/// The optional campus must be one of those campuses, or the request is refused. Needs the Students module with the View right.
/// The filters combine: a search over name, admission number, roll number and guardian phone, the status, the gender and the
/// academic year of the enrolment.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentDirectoryQuery
{
    /// <summary>Matches part of a name, an admission number, a roll number or the guardian's phone. Optional.</summary>
    public string? Search { get; init; }

    /// <summary>Only students enrolled on this campus. Optional.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only students with this status. Optional.</summary>
    public StudentStatus? Status { get; init; }

    /// <summary>Only students of this gender. Optional.</summary>
    public Gender? Gender { get; init; }

    /// <summary>Only students enrolled in a class of this academic year, for example 2026-27. Optional.</summary>
    public string? AcademicYear { get; init; }

    /// <summary>Only students enrolled in a class of this grade (level), for example Class 5. Optional.</summary>
    public ClassLevel? Grade { get; init; }

    /// <summary>Only students on the roster of this section (EDP-30). Optional; must be a section of the school.</summary>
    public Guid? SectionId { get; init; }

    /// <summary>
    /// The right the user must hold on a campus for its students to be listed. Set by the export, never by a request.
    /// </summary>
    public AccessRight CampusRight { get; init; } = AccessRight.View;

    /// <summary>Set by callers that show the guardian's phone masked, never bound from a request.</summary>
    public bool MatchGuardianPhone { get; init; } = true;
}

public class GetStudentDirectoryQueryValidator : AbstractValidator<GetStudentDirectoryQuery>
{
    public GetStudentDirectoryQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Status).IsInEnum().When(q => q.Status is not null);
        RuleFor(q => q.Gender).IsInEnum().When(q => q.Gender is not null);
        RuleFor(q => q.AcademicYear).MaximumLength(ClassOffering.AcademicYearMaxLength).When(q => !string.IsNullOrWhiteSpace(q.AcademicYear));
        RuleFor(q => q.Grade).IsInEnum().When(q => q.Grade is not null);
        RuleFor(q => q.SectionId).NotEqual(Guid.Empty).When(q => q.SectionId is not null);
    }
}

public class GetStudentDirectoryQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetStudentDirectoryQueryHandler(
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

    public async Task<IReadOnlyList<StudentDirectoryItemDto>> Handle(GetStudentDirectoryQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var search = request.Search?.Trim().ToLowerInvariant();
        var academicYear = string.IsNullOrWhiteSpace(request.AcademicYear) ? null : request.AcademicYear.Trim();

        // null means every campus: the school's administrators and the master tenant.
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Students, request.CampusRight, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, request.CampusRight, cancellationToken);
            requestedCampusId = campusId;
        }

        // The students with an enrolment on a campus the request may see (and on the requested campus and year, when given).
        var enrolledStudentIds = _context.Enrolments
            .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => new { e.StudentUserDetailsId, o.CampusId, o.AcademicYear, o.Level })
            .Where(x => allowed == null || allowed.Contains(x.CampusId))
            .Where(x => requestedCampusId == null || x.CampusId == requestedCampusId)
            .Where(x => academicYear == null || x.AcademicYear == academicYear)
            .Where(x => request.Grade == null || x.Level == request.Grade)
            .Select(x => x.StudentUserDetailsId);

        // The students on the roster of the requested section (EDP-30), when a section is asked for.
        List<int>? sectionStudentIds = null;
        if (request.SectionId is { } sectionPublicId)
        {
            var sectionId = await _context.Sections.ResolveIdAsync(sectionPublicId, cancellationToken);
            sectionStudentIds = await _context.SectionStudents
                .Where(s => s.SectionId == sectionId)
                .Select(s => s.StudentUserDetailsId)
                .ToListAsync(cancellationToken);
        }

        // A teacher sees only the students on the rosters of their own sections.
        var teacherStudentIds = await StudentDirectoryAccess.TeacherRosterStudentIdsAsync(_context, _identityService, _user, cancellationToken);
        if (teacherStudentIds is not null)
        {
            enrolledStudentIds = enrolledStudentIds.Where(id => teacherStudentIds.Contains(id));
        }

        // Roll numbers match the search too, so their students are found by a roll number.
        var rollNumberStudentIds = search == null
            ? null
            : _context.Enrolments
                .Where(e => e.RollNumber != null && e.RollNumber.ToLower().Contains(search))
                .Select(e => e.StudentUserDetailsId);

        // A name search matches every word somewhere in the full name, so "First Last" finds the student.
        var nameMatches = _context.UserDetails.AsQueryable();
        foreach (var word in search?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [])
        {
            nameMatches = nameMatches.Where(u => u.FirstName.ToLower().Contains(word)
                || (u.MiddleName != null && u.MiddleName.ToLower().Contains(word))
                || u.LastName.ToLower().Contains(word));
        }

        var nameMatchIds = nameMatches.Select(u => u.Id);

        var students = await _context.StudentProfiles
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && enrolledStudentIds.Contains(s.UserDetailsId))
            .Where(s => request.Status == null || s.Status == request.Status)
            .Where(s => request.Gender == null || s.Gender == request.Gender)
            .Where(s => sectionStudentIds == null || sectionStudentIds.Contains(s.UserDetailsId))
            .Where(s => search == null
                || nameMatchIds.Contains(s.UserDetailsId)
                || (s.UserDetails.AdmissionNumber != null && s.UserDetails.AdmissionNumber.ToLower().Contains(search))
                || (request.MatchGuardianPhone && s.GuardianPhone.ToLower().Contains(search))
                || rollNumberStudentIds!.Contains(s.UserDetailsId))
            .OrderBy(s => s.UserDetails.FirstName).ThenBy(s => s.UserDetails.LastName)
            .Select(s => new
            {
                s.UserDetailsId,
                s.UserDetails.PublicId,
                s.UserDetails.FirstName,
                s.UserDetails.MiddleName,
                s.UserDetails.LastName,
                s.UserDetails.AdmissionNumber,
                s.ClassApplied,
                s.AdmissionDate,
                s.GuardianPhone,
                s.Gender,
                s.Status,
            })
            .ToListAsync(cancellationToken);

        // The latest enrolment of each student on a campus the user may view: its roll number, campus and academic year.
        var ids = students.Select(s => s.UserDetailsId).ToList();
        var latest = await _context.Enrolments
            .Join(_context.ClassOfferings, e => e.ClassOfferingId, o => o.Id, (e, o) => new { e, o })
            .Join(_context.Campuses, x => x.o.CampusId, c => c.Id, (x, c) => new { x.e, x.o.AcademicYear, x.o.Level, CampusName = c.Name, x.o.CampusId })
            .Where(x => ids.Contains(x.e.StudentUserDetailsId))
            .Where(x => allowed == null || allowed.Contains(x.CampusId))
            .Where(x => requestedCampusId == null || x.CampusId == requestedCampusId)
            .OrderByDescending(x => x.e.Id)
            .Select(x => new { x.e.StudentUserDetailsId, x.e.RollNumber, x.e.ClassOfferingId, x.CampusName, x.AcademicYear, x.Level })
            .ToListAsync(cancellationToken);
        var latestByStudent = latest.GroupBy(x => x.StudentUserDetailsId).ToDictionary(g => g.Key, g => g.First());

        // The section of each student in each class: a student sits on one roster per class.
        var sections = (await _context.SectionStudents
                .Where(m => ids.Contains(m.StudentUserDetailsId))
                .Join(_context.Sections, m => m.SectionId, x => x.Id, (m, x) => new { m.StudentUserDetailsId, x.ClassOfferingId, x.Name })
                .ToListAsync(cancellationToken))
            .GroupBy(x => (x.StudentUserDetailsId, x.ClassOfferingId))
            .ToDictionary(g => g.Key, g => g.First().Name);

        // The primary guardian: the first with legal custody, otherwise the first linked.
        var guardians = (await _context.ParentStudents
                .Where(link => ids.Contains(link.StudentUserDetailsId))
                .Join(_context.UserDetails, link => link.ParentUserDetailsId, u => u.Id, (link, u) => new { link.Id, link.StudentUserDetailsId, link.HasLegalCustody, u.FirstName, u.LastName })
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.HasLegalCustody).ThenBy(x => x.Id).Select(x => $"{x.FirstName} {x.LastName}").First());

        return students.Select(s =>
        {
            latestByStudent.TryGetValue(s.UserDetailsId, out var last);
            return new StudentDirectoryItemDto(
                s.PublicId,
                s.FirstName,
                s.MiddleName,
                s.LastName,
                s.ClassApplied,
                s.AdmissionDate,
                s.GuardianPhone,
                s.AdmissionNumber,
                last?.RollNumber,
                last?.CampusName,
                last?.AcademicYear,
                s.Gender,
                s.Status,
                last?.Level,
                last is null ? null : sections.GetValueOrDefault((s.UserDetailsId, last.ClassOfferingId)),
                guardians.GetValueOrDefault(s.UserDetailsId));
        }).ToList();
    }
}
