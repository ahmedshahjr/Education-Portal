using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using FluentValidation.Results;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homerooms.Commands.AssignHomeroomTeacher;

/// <summary>
/// Makes a teacher the homeroom teacher of one section of a class on a campus (EDP-63). The teacher must be a teacher of the
/// school, the class must be on the campus, and the section must not already have a homeroom teacher. Needs the Academic setup
/// module and the Edit right, and access to the campus.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
public record AssignHomeroomTeacherCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus the section belongs to.</summary>
    public Guid CampusId { get; init; }

    /// <summary>The class offering the section belongs to.</summary>
    public Guid ClassOfferingId { get; init; }

    /// <summary>The section letter or name, such as <c>A</c>.</summary>
    public string Section { get; init; } = string.Empty;

    /// <summary>The teacher's person id (the id the staff directory returns).</summary>
    public Guid TeacherId { get; init; }
}

public class AssignHomeroomTeacherCommandValidator : AbstractValidator<AssignHomeroomTeacherCommand>
{
    public AssignHomeroomTeacherCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.ClassOfferingId).NotEmpty();
        RuleFor(c => c.TeacherId).NotEmpty();
        RuleFor(c => c.Section).NotEmpty().MaximumLength(HomeroomAssignment.SectionMaxLength);
    }
}

public class AssignHomeroomTeacherCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;

    public AssignHomeroomTeacherCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    private static EducationPortal.Application.Common.Exceptions.ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);

    public async Task<Guid> Handle(AssignHomeroomTeacherCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var campus = await _context.Campuses.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.CampusId, cancellationToken);
        Guard.Against.NotFound(request.CampusId, campus);
        await _campusAccess.EnsureCampusAsync(campus.Id, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        var offering = await _context.ClassOfferings.FirstOrDefaultAsync(o => o.SchoolId == schoolId && o.PublicId == request.ClassOfferingId, cancellationToken);
        Guard.Against.NotFound(request.ClassOfferingId, offering);
        if (offering.CampusId != campus.Id)
        {
            throw Invalid("ClassOfferingId", ValidationMessages.HomeroomClassNotOnCampus);
        }

        var teacher = await _context.UserDetails.FirstOrDefaultAsync(u => u.SchoolId == schoolId && u.PublicId == request.TeacherId, cancellationToken);
        Guard.Against.NotFound(request.TeacherId, teacher);
        if (teacher.UserType != UserType.Teacher)
        {
            throw Invalid("TeacherId", ValidationMessages.HomeroomTeacherNotTeacher);
        }

        var section = request.Section.Trim();
        if (await _context.HomeroomAssignments.AnyAsync(
                h => h.SchoolId == schoolId && h.CampusId == campus.Id && h.ClassOfferingId == offering.Id && h.Section == section,
                cancellationToken))
        {
            throw Invalid("Section", ValidationMessages.HomeroomSectionTaken);
        }

        var assignment = HomeroomAssignment.Create(schoolId, campus.Id, offering.Id, section, teacher.Id);
        _context.HomeroomAssignments.Add(assignment);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.HomeroomAssigned,
            SecurityAuditOutcome.Success,
            targetType: nameof(HomeroomAssignment),
            targetId: assignment.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

        return assignment.PublicId;
    }
}
