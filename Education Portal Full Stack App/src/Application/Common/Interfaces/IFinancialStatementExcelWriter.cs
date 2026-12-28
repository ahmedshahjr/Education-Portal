using EducationPortal.Application.Accounting.Common;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Writes a financial statement as an Excel workbook (EDP-47). Implemented in Infrastructure.</summary>
public interface IFinancialStatementExcelWriter
{
    byte[] Write(FinancialStatementDto statement);
}
