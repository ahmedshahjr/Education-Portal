using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.SetSectionRoster;

/// <summary>
/// Sets the students of a section (EDP-33). Every student must be an active student of the section's class, so a student
/// of another class cannot be put in the section. The roster is replaced in one save. Needs the Academic setup module and the
/// Create right on the section's campus.
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
public record SetSectionRosterCommand
{
    public Guid SectionId { get; init; }

    /// <summary>The students of the section. Repeats are ignored; an empty list empties the section.</summary>
    public IReadOnlyList<Guid> StudentIds { get; init; } = [];
}

public class SetSectionRosterCommandValidator : AbstractValidator<SetSectionRosterCommand>
{
    public SetSectionRosterCommandValidator()
    {
        RuleFor(c => c.SectionId).NotEmpty();
        RuleForEach(c => c.StudentIds).NotEmpty();
    }
}

public class SetSectionRosterCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public SetSectionRosterCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(SetSectionRosterCommand request, CancellationToken cancellationToken)
    {
        var sectionId = await _context.Sections.ResolveIdAsync(request.SectionId, cancellationToken);
        var section = await _context.Sections.AsNoTracking().SingleAsync(s => s.Id == sectionId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(section.CampusId, ModuleCode.AcademicSetup, AccessRight.Create, cancellationToken);

        var wanted = request.StudentIds.Distinct().ToList();
        var students = await _context.UserDetails.AsNoTracking()
            .Where(u => wanted.Contains(u.PublicId))
            .Select(u => new { u.Id, u.PublicId })
            .ToListAsync(cancellationToken);
        if (students.Count != wanted.Count)
        {
            throw new NotFoundException(wanted.Except(students.Select(s => s.PublicId)).First().ToString(), nameof(UserDetails));
        }

        var studentIds = students.Select(s => s.Id).ToList();
        var activeInClass = await _context.Enrolments.AsNoTracking()
            .Where(e => e.ClassOfferingId == section.ClassOfferingId && e.Status == EnrolmentStatus.Active && studentIds.Contains(e.StudentUserDetailsId))
            .Select(e => e.StudentUserDetailsId)
            .ToListAsync(cancellationToken);
        if (studentIds.Except(activeInClass).Any())
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.StudentIds), ValidationMessages.SectionStudentNotEnrolled)]);
        }

        var current = await _context.SectionStudents.Where(s => s.SectionId == sectionId).ToListAsync(cancellationToken);
        _context.SectionStudents.RemoveRange(current.Where(s => !studentIds.Contains(s.StudentUserDetailsId)));
        var alreadyIn = current.Select(s => s.StudentUserDetailsId).ToHashSet();
        foreach (var studentId in studentIds.Where(id => !alreadyIn.Contains(id)))
        {
            _context.SectionStudents.Add(SectionStudent.Create(section.SchoolId, sectionId, studentId));
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
