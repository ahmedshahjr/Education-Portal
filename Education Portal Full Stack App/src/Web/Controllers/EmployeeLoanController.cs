using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.SettleEmployeeLoan;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetEmployeeLoans;
using EducationPortal.Application.HrPayroll.Queries.GetMyEmployeeLoans;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/EmployeeLoans")]
public class EmployeeLoanController(
    IRequestRules rules,
    GetEmployeeLoansQueryHandler getLoans,
    RequestEmployeeLoanCommandHandler requestLoan,
    DecideEmployeeLoanCommandHandler decideLoan,
    GetMyEmployeeLoansQueryHandler getMyLoans,
    SettleEmployeeLoanCommandHandler settleLoan) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the employee loans of a campus")]
    [EndpointDescription("Returns the loans of one campus with their instalments and the balance still to recover. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<EmployeeLoanDto>>> GetLoans(Guid? schoolId, Guid campusId, EmployeeLoanStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetEmployeeLoansQuery { SchoolId = schoolId, CampusId = campusId, Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLoans.Handle(query, cancellationToken));
    }

    [HttpGet("my")]
    [EndpointSummary("List my own loans")]
    [EndpointDescription("Returns the signed-in person's own loans with their instalments. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<EmployeeLoanDto>>> GetOwnLoans(CancellationToken cancellationToken)
    {
        var query = new GetMyEmployeeLoansQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyLoans.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Request an employee loan")]
    [EndpointDescription("Records a pending loan. Its instalments are created when a second person approves it. Needs the Create right on HR and payroll.")]
    public async Task<ActionResult<Guid>> RequestLoan(Guid? schoolId, RequestEmployeeLoanCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await requestLoan.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a pending employee loan")]
    [EndpointDescription("A second person approves (creating the instalments) or rejects a pending loan. The requester cannot decide it. Needs the Approve right on HR and payroll.")]
    public async Task<IActionResult> Decide(Guid id, Guid? schoolId, DecideEmployeeLoanCommand command, CancellationToken cancellationToken)
    {
        var request = command with { LoanId = id, SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await decideLoan.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/settlement")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Settle an employee loan early or at exit")]
    [EndpointDescription("Records the whole balance of an active loan as repaid outside its schedule. Neither the requester nor the borrower can record it. Needs the Approve right on HR and payroll.")]
    public async Task<IActionResult> Settle(Guid id, Guid? schoolId, SettleEmployeeLoanCommand command, CancellationToken cancellationToken)
    {
        var request = command with { LoanId = id, SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await settleLoan.Handle(request, cancellationToken);
        return NoContent();
    }
}
