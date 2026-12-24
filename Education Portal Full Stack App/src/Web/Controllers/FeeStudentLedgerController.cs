using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeStudentLedger;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The fee ledger of one student, opened from the defaulter aging report (Fees module, EDP-42).</summary>
[Route("api/FeeStudentLedger")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeStudentLedgerController(
    IRequestRules rules,
    GetFeeStudentLedgerQueryHandler getLedger) : ApiControllerBase
{
    [HttpGet("{studentId:guid}")]
    [EndpointSummary("Student fee ledger")]
    [EndpointDescription("Returns the invoices, receipts and reversals of one student with the running balance, for the campuses the user may see. Needs the Fees module with the View right.")]
    public async Task<ActionResult<FeeStudentLedgerDto>> GetFeeStudentLedger(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetFeeStudentLedgerQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLedger.Handle(query, cancellationToken));
    }
}
