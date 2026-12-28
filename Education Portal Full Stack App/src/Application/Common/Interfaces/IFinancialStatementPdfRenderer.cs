using EducationPortal.Application.Accounting.Common;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Draws a financial statement as a PDF (EDP-47). Implemented in Infrastructure.</summary>
public interface IFinancialStatementPdfRenderer
{
    byte[] Render(FinancialStatementDto statement);
}
