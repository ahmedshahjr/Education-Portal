using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Accounting.Commands.PostFeeReceiptPostings;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Accounting.Commands.RetryFailedPostings;

/// <summary>
/// Posts again the failed fee postings the user may act on (EDP-46), now rather than at the job's next run. It reuses the posting handlers
/// on exactly those postings, so a retry posts each one at most once. Needs the Accounting module and the edit right on the campus.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Edit)]
public record RetryFailedPostingsCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }
}

public record RetryFailedPostingsResult(int Posted, int Failed);

public class RetryFailedPostingsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly PostFeePostingsCommandHandler _postInvoices;
    private readonly PostFeeReceiptPostingsCommandHandler _postReceipts;
    private readonly TimeProvider _time;

    public RetryFailedPostingsCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        PostFeePostingsCommandHandler postInvoices,
        PostFeeReceiptPostingsCommandHandler postReceipts,
        TimeProvider time)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _postInvoices = postInvoices;
        _postReceipts = postReceipts;
        _time = time;
    }

    public async Task<RetryFailedPostingsResult> Handle(RetryFailedPostingsCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Accounting, AccessRight.Edit, cancellationToken);

        var invoiceIds = await _context.FeePostings
            .Where(p => p.SchoolId == schoolId && p.Status == FeePostingStatus.Failed)
            .Where(p => allowed == null || allowed.Contains(p.CampusId))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        var receiptIds = await _context.FeeReceiptPostings
            .Where(p => p.SchoolId == schoolId && p.Status == FeePostingStatus.Failed)
            .Where(p => allowed == null || allowed.Contains(p.CampusId))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var now = _time.GetUtcNow();
        var invoices = invoiceIds.Count == 0
            ? new PostFeePostingsResult(0, 0)
            : await _postInvoices.Handle(new PostFeePostingsCommand { Now = now, Limit = invoiceIds.Count, PostingIds = invoiceIds }, cancellationToken);
        var receipts = receiptIds.Count == 0
            ? new PostFeeReceiptPostingsResult(0, 0)
            : await _postReceipts.Handle(new PostFeeReceiptPostingsCommand { Now = now, Limit = receiptIds.Count, PostingIds = receiptIds }, cancellationToken);

        return new RetryFailedPostingsResult(invoices.Posted + receipts.Posted, invoices.Failed + receipts.Failed);
    }
}
