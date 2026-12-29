using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Narrows invoices to a grade and a section (EDP-41): those of students placed there in the invoice's year and campus, the
/// same rule as the Section column. A blank section and no grade keep every invoice.
/// </summary>
public static class FeeInvoiceClassFilter
{
    public static IQueryable<FeeInvoice> InClass(this IQueryable<FeeInvoice> invoices, IApplicationDbContext context, ClassLevel? level, string? section)
    {
        var sectionName = section?.Trim();
        if (level is null && string.IsNullOrEmpty(sectionName))
        {
            return invoices;
        }

        var anySection = string.IsNullOrEmpty(sectionName);
        var placements = StudentPlacements.From(context);
        return invoices.Where(i => placements.Any(p => p.StudentUserDetailsId == i.StudentUserDetailsId
            && p.AcademicYear == i.AcademicYear
            && p.CampusId == i.CampusId
            && (level == null || p.Level == level)
            && (anySection || p.SectionName == sectionName)));
    }
}
