using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Draws one published exam-term result as a PDF report card (EDP-65).</summary>
public interface IPublishedResultRenderer
{
    byte[] Render(PublishedResultPdfModel model);
}
