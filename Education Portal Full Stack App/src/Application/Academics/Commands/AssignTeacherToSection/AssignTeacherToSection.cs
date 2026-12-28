using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Academics.Commands.AssignTeacherToSection;

/// <summary>Assigns a teacher of the school to a section, on the section's campus. Needs the Academic setup module and the Create right.</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
public record AssignTeacherToSectionCommand
{
    public Guid SectionId { get; init; }

    public Guid TeacherId { get; init; }
}

public class AssignTeacherToSectionCommandValidator : AbstractValidator<AssignTeacherToSectionCommand>
{
    public AssignTeacherToSectionCommandValidator()
    {
        RuleFor(c => c.SectionId).NotEmpty();
        RuleFor(c => c.TeacherId).NotEmpty();
    }
}

public class AssignTeacherToSectionCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public AssignTeacherToSectionCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(AssignTeacherToSectionCommand request, CancellationToken cancellationToken)
    {
        var sectionId = await _context.Sections.ResolveIdAsync(request.SectionId, cancellationToken);
        var teacherId = await _context.UserDetails.ResolveIdAsync(request.TeacherId, cancellationToken);

        var section = await _context.Sections.AsNoTracking().SingleAsync(s => s.Id == sectionId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(section.CampusId, ModuleCode.AcademicSetup, AccessRight.Create, cancellationToken);

        var teacherType = await _context.UserDetails.Where(u => u.Id == teacherId).Select(u => u.UserType).SingleAsync(cancellationToken);
        if (teacherType != UserType.Teacher)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.TeacherId), ValidationMessages.PersonIsNotTeacher)]);
        }

        var alreadyAssigned = await _context.TeacherSectionAssignments.AnyAsync(
            a => a.SectionId == sectionId && a.TeacherUserDetailsId == teacherId, cancellationToken);
        if (alreadyAssigned)
        {
            return;
        }

        _context.TeacherSectionAssignments.Add(Domain.Entities.TeacherSectionAssignment.Create(_tenant.SchoolId, sectionId, teacherId));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
