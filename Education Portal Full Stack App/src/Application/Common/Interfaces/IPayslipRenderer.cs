using EducationPortal.Application.HrPayroll.Queries.GetPayslip;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>Turns a payslip into a PDF document. Implemented in Infrastructure.</summary>
public interface IPayslipRenderer
{
    byte[] Render(PayslipDto payslip);
}
