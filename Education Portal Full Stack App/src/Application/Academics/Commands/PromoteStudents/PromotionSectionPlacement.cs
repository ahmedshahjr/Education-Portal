using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.PromoteStudents;

/// <summary>Puts promoted and repeated students in the chosen section of their next class (EDP-38).</summary>
public class PromotionSectionPlacement
{
    private readonly IApplicationDbContext _context;

    public PromotionSectionPlacement(IApplicationDbContext context) => _context = context;

    /// <summary>The chosen section, which must belong to the target class. <c>null</c> when none was chosen.</summary>
    public async Task<Section?> FindAsync(Guid? sectionId, int? classOfferingId, string field, CancellationToken cancellationToken)
    {
        if (sectionId is not { } publicId)
        {
            return null;
        }

        var id = await _context.Sections.ResolveIdAsync(publicId, cancellationToken);
        var section = await _context.Sections.AsNoTracking().SingleAsync(s => s.Id == id, cancellationToken);
        if (section.ClassOfferingId != classOfferingId)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(field, ValidationMessages.PromotionSectionNotInClass)]);
        }

        return section;
    }

    /// <summary>Adds the student to the section. Saved with the promotion, in one transaction.</summary>
    public void Place(Section? section, int studentUserDetailsId)
    {
        if (section is not null)
        {
            _context.SectionStudents.Add(SectionStudent.Create(section.SchoolId, section.Id, studentUserDetailsId));
        }
    }
}
