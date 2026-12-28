using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Library.Commands.AddLibraryBook;
using EducationPortal.Application.Library.Commands.IssueLibraryLoan;
using EducationPortal.Application.Library.Commands.RemoveLibraryBook;
using EducationPortal.Application.Library.Commands.RemoveLibraryCopy;
using EducationPortal.Application.Library.Commands.ReturnLibraryLoan;
using EducationPortal.Application.Library.Commands.SettleLibraryFine;
using EducationPortal.Application.Library.Commands.UpdateLibrarySettings;
using EducationPortal.Application.Library.Queries.GetLibrarySettings;
using EducationPortal.Application.Library.Commands.WriteOffLibraryCopy;
using EducationPortal.Application.Library.Commands.WriteOffLibraryLoan;
using EducationPortal.Application.Library.Queries.GetLibraryBook;
using EducationPortal.Application.Library.Queries.GetLibraryBorrowers;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Library.Queries.GetLibraryCatalog;
using EducationPortal.Application.Library.Queries.GetMyLibraryLoans;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The library catalogue, circulation and write-offs (EDP-67, Library module). Each action checks the module and rights first.</summary>
[Route("api/Library")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class LibraryController(
    IRequestRules rules,
    GetLibraryCatalogQueryHandler getCatalog,
    GetLibraryBookQueryHandler getBook,
    GetMyLibraryLoansQueryHandler getMyLoans,
    GetLibraryBorrowersQueryHandler getBorrowers,
    AddLibraryBookCommandHandler addBook,
    RemoveLibraryBookCommandHandler removeBook,
    RemoveLibraryCopyCommandHandler removeCopy,
    IssueLibraryLoanCommandHandler issueLoan,
    ReturnLibraryLoanCommandHandler returnLoan,
    SettleLibraryFineCommandHandler settleFine,
    GetLibrarySettingsQueryHandler getSettings,
    UpdateLibrarySettingsCommandHandler updateSettings,
    WriteOffLibraryCopyCommandHandler writeOff,
    WriteOffLibraryLoanCommandHandler writeOffLoan) : ApiControllerBase
{
    [HttpGet("catalog")]
    [EndpointSummary("The library catalogue and open loans")]
    [EndpointDescription("Returns the titles with their copy counts and the open loans with due dates, overdue days and the fine so far, on the campuses the user may view. Optional filters: search (ISBN, title, barcode, borrower name), category, copy status and overdue only. Needs the Library module and the View right.")]
    public async Task<ActionResult<LibraryCatalogDto>> GetCatalog(
        [FromQuery] Guid? campusId,
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] LibraryCopyStatus? copyStatus,
        [FromQuery] bool overdueOnly,
        CancellationToken cancellationToken)
    {
        var query = new GetLibraryCatalogQuery { CampusId = campusId, Search = search, Category = category, CopyStatus = copyStatus, OverdueOnly = overdueOnly };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getCatalog.Handle(query, cancellationToken));
    }

    [HttpGet("my-loans")]
    [EndpointSummary("My borrowed books")]
    [EndpointDescription("Returns the signed-in person's own loans, newest first. Needs the Library module.")]
    public async Task<ActionResult<IReadOnlyList<MyLibraryLoanDto>>> GetMyLoans(CancellationToken cancellationToken)
    {
        var query = new GetMyLibraryLoansQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyLoans.Handle(query, cancellationToken));
    }

    [HttpGet("books/{id:guid}")]
    [EndpointSummary("A title with its copies and circulation history")]
    [EndpointDescription("Returns one title with its physical copies (status, and the current holder and due date while issued) and its most recent circulation history. Needs the Library module and the View right on the title's campus.")]
    public async Task<ActionResult<LibraryBookDetailDto>> GetBook(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetLibraryBookQuery { BookId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getBook.Handle(query, cancellationToken));
    }

    [HttpGet("borrowers")]
    [EndpointSummary("The people a copy can be lent to")]
    [EndpointDescription("Returns the students or the staff of the campus by name, for the lending form. Needs the Library module and the Edit right on the campus.")]
    public async Task<ActionResult<IReadOnlyList<LibraryBorrowerDto>>> GetBorrowers([FromQuery] Guid campusId, [FromQuery] LibraryBorrowerType borrowerType, CancellationToken cancellationToken)
    {
        var query = new GetLibraryBorrowersQuery { CampusId = campusId, BorrowerType = borrowerType };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getBorrowers.Handle(query, cancellationToken));
    }

    [HttpPost("books")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a title with its copies")]
    [EndpointDescription("Adds a title and its physical copies, each with a barcode unique on the campus. Needs the Library module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> AddBook(AddLibraryBookCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await addBook.Handle(command, cancellationToken));
    }

    [HttpDelete("books/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Remove a title entered by mistake")]
    [EndpointDescription("Removes a title and its copies when none was ever lent. Needs the Library module and the Delete right on the campus.")]
    public async Task<IActionResult> RemoveBook(Guid id, CancellationToken cancellationToken)
    {
        var command = new RemoveLibraryBookCommand { BookId = id };
        await rules.CheckAsync(command, cancellationToken);
        await removeBook.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("copies/remove")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Remove a copy entered by mistake")]
    [EndpointDescription("Removes a copy that was never lent. Needs the Library module and the Delete right on the campus.")]
    public async Task<IActionResult> RemoveCopy(RemoveLibraryCopyCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await removeCopy.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("loans")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Issue a copy to a borrower")]
    [EndpointDescription("Lends an available copy to a student or staff member, within the loan limit and with no overdue book. Needs the Library module and the Edit right on the campus.")]
    public async Task<IActionResult> IssueLoan(IssueLibraryLoanCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await issueLoan.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("loans/return")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Return a copy")]
    [EndpointDescription("Takes a copy back by its barcode and returns the capped overdue fine. Needs the Library module and the Edit right on the campus.")]
    public async Task<ActionResult<decimal>> ReturnLoan(ReturnLibraryLoanCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await returnLoan.Handle(command, cancellationToken));
    }

    [HttpPost("copies/write-off")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Write off a lost or damaged copy")]
    [EndpointDescription("The Principal writes a copy off as lost or damaged with a reason. Needs the Library module and the Approve right on the campus.")]
    public async Task<IActionResult> WriteOff(WriteOffLibraryCopyCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await writeOff.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("loans/lost")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Close a loan whose copy is lost")]
    [EndpointDescription("The Principal writes the copy off as lost on its open loan, with a reason, and the book's replacement cost is charged. Returns the charge. Needs the Library module and the Approve right on the campus.")]
    public async Task<ActionResult<decimal>> WriteOffLoan(WriteOffLibraryLoanCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await writeOffLoan.Handle(command, cancellationToken));
    }

    [HttpPost("loans/fine/settle")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Settle the overdue fine of a returned copy")]
    [EndpointDescription("Records that the fine on the copy's most recent returned loan was paid at the counter, once. Returns the amount settled. Needs the Library module and the Edit right on the campus.")]
    public async Task<ActionResult<decimal>> SettleFine(SettleLibraryFineCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await settleFine.Handle(command, cancellationToken));
    }

    [HttpGet("settings")]
    [EndpointSummary("The library's circulation rules")]
    [EndpointDescription("Returns the school's loan limits, loan period and overdue fine with its cap, or the defaults where the school has not changed them. Needs the Library module and the View right.")]
    public async Task<ActionResult<LibrarySettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        var query = new GetLibrarySettingsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSettings.Handle(query, cancellationToken));
    }

    [HttpPut("settings")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Save the library's circulation rules")]
    [EndpointDescription("Replaces the school's loan limits, loan period and overdue fine with its cap. Applies to loans issued and returns recorded after the change. Needs the Library module and the Edit right.")]
    public async Task<IActionResult> UpdateSettings(UpdateLibrarySettingsCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await updateSettings.Handle(command, cancellationToken);
        return NoContent();
    }
}
