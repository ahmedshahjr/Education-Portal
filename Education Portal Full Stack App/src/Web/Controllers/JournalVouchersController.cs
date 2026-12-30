using EducationPortal.Application.Accounting.Commands.ApproveJournalVoucher;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Commands.ReverseJournalVoucher;
using EducationPortal.Application.Accounting.Commands.UploadVoucherAttachment;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetJournalVoucher;
using EducationPortal.Application.Accounting.Queries.GetJournalVouchers;
using EducationPortal.Application.Accounting.Queries.GetVoucherAttachmentFile;
using EducationPortal.Application.Accounting.Queries.GetVoucherAttachments;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Manual journal vouchers (Accounting module, EDP-45). Posted vouchers are never edited; a correction is a reversal.</summary>
[Route("api/JournalVouchers")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class JournalVouchersController(
    IRequestRules rules,
    GetJournalVouchersQueryHandler getVouchers,
    GetJournalVoucherQueryHandler getVoucher,
    PostJournalVoucherCommandHandler postVoucher,
    ReverseJournalVoucherCommandHandler reverseVoucher,
    ApproveJournalVoucherCommandHandler approveVoucher,
    GetVoucherAttachmentsQueryHandler getAttachments,
    GetVoucherAttachmentFileQueryHandler getAttachmentFile,
    UploadVoucherAttachmentCommandHandler uploadAttachment) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List vouchers")]
    [EndpointDescription("Returns the school's vouchers, newest first, for the campuses the user may view. Needs the Accounting module.")]
    public async Task<ActionResult<IReadOnlyList<JournalVoucherDto>>> GetVouchers(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetJournalVouchersQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVouchers.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Read a voucher")]
    [EndpointDescription("Returns a voucher with its lines. Needs the Accounting module and the view right on its campus.")]
    public async Task<ActionResult<JournalVoucherDetailDto>> GetVoucher(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetJournalVoucherQuery { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVoucher.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Post a voucher")]
    [EndpointDescription("Posts a balanced voucher to a campus. Needs the Accounting module and the create right on the campus.")]
    public async Task<ActionResult<Guid>> PostVoucher(Guid? schoolId, PostJournalVoucherCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await postVoucher.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/reverse")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Reverse a voucher")]
    [EndpointDescription("Posts a reversing voucher dated today and marks the original reversed. The poster cannot approve it. Needs the Approve right.")]
    public async Task<ActionResult<Guid>> ReverseVoucher(Guid? schoolId, Guid id, ReverseJournalVoucherCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await reverseVoucher.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve a voucher")]
    [EndpointDescription("Records a second person's approval of a posted voucher. The poster cannot approve it. Needs the Accounting module and the Approve right on the campus.")]
    public async Task<IActionResult> ApproveVoucher(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var command = new ApproveJournalVoucherCommand { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(command, cancellationToken);
        await approveVoucher.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/attachments")]
    [EndpointSummary("List the attachments of a voucher")]
    [EndpointDescription("Lists the support documents of a voucher. Needs the Accounting module and the view right on its campus.")]
    public async Task<ActionResult<IReadOnlyList<VoucherAttachmentDto>>> GetAttachments(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetVoucherAttachmentsQuery { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAttachments.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    [Produces("application/octet-stream")] // the file's own type is set on the response; this lets the client generator type it as a file
    [EndpointSummary("Download an attachment of a voucher")]
    [EndpointDescription("Returns one support document, as an attachment. Needs the Accounting module and the view right on the voucher's campus.")]
    public async Task<IActionResult> GetAttachmentFile(Guid? schoolId, Guid id, Guid attachmentId, CancellationToken cancellationToken)
    {
        var query = new GetVoucherAttachmentFileQuery { SchoolId = schoolId, VoucherId = id, AttachmentId = attachmentId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getAttachmentFile.Handle(query, cancellationToken);

        // Always an attachment, never inline: a browser must not render an uploaded file as a page (SEC-INPUT-04).
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("{id:guid}/attachments")]
    [RequestSizeLimit(HomeworkFileRules.MaxBytes + 64 * 1024)]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Attach a document to a voucher")]
    [EndpointDescription("Stores a PDF, PNG, JPEG or WebP of at most 10 MB after a malware scan. A voucher takes at most five. Needs the Accounting module and the create right on the voucher's campus.")]
    public async Task<IActionResult> UploadAttachment(Guid? schoolId, Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest();
        }

        // Read at most one byte past the limit, so an oversized file is refused without being held in memory.
        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, HomeworkFileRules.MaxBytes + 1, cancellationToken);

        var command = new UploadVoucherAttachmentCommand
        {
            SchoolId = schoolId,
            VoucherId = id,
            FileName = file.FileName,
            Content = buffer.ToArray(),
        };
        await rules.CheckAsync(command, cancellationToken);
        await uploadAttachment.Handle(command, cancellationToken);
        return NoContent();
    }
}
