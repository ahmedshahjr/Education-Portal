using EducationPortal.Application.Branding.Queries.GetBrandingImage;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentPortal.Common;

/// <summary>Draws one published term as a report card for a student, with the student's name (EDP-64, EDP-65). Shared by the student and the parent download.</summary>
public static class PublishedResultPdf
{
    public static async Task<(byte[] Content, string FileName)> RenderAsync(
        IApplicationDbContext context,
        IPublishedResultRenderer renderer,
        int studentId,
        MyTermResultDto term,
        CancellationToken cancellationToken)
    {
        var studentName = await context.UserDetails.AsNoTracking()
            .Where(u => u.Id == studentId)
            .Select(u => u.FirstName + " " + u.LastName)
            .SingleAsync(cancellationToken);

        // The school's logo (the request's school, so the tenant filter applies); a school without one gets a report card without it.
        var logo = await context.BrandingImages.AsNoTracking()
            .Where(i => i.Kind == BrandingImageKind.Logo)
            .Select(i => new BrandingImageDto(i.ContentType, i.Content))
            .SingleOrDefaultAsync(cancellationToken);

        return (renderer.Render(new PublishedResultPdfModel(studentName.Trim(), term, logo)), $"report-card-{term.ExamTermName}.pdf");
    }
}
