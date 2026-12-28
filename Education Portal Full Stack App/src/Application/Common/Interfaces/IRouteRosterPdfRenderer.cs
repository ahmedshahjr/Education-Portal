using EducationPortal.Application.Transport.Queries.GetRouteRosterPdf;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Draws a route's passenger roster as a PDF (EDP-71).</summary>
public interface IRouteRosterPdfRenderer
{
    byte[] Render(RouteRosterPdfModel roster);
}
