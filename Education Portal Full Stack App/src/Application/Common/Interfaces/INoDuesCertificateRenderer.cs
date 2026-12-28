using EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Turns a No-Dues certificate into a PDF document. Implemented in Infrastructure.</summary>
public interface INoDuesCertificateRenderer
{
    byte[] Render(NoDuesCertificateDto certificate);
}
