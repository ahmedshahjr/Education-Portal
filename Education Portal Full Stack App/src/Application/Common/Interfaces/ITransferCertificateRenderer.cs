using EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Turns an issued Transfer Certificate into a PDF document. Implemented in Infrastructure.</summary>
public interface ITransferCertificateRenderer
{
    byte[] Render(TransferCertificateDocumentDto certificate);
}
