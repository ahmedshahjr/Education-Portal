using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Queries.GetVoucherAttachmentFile;

/// <summary>One support document with its bytes (EDP-90). Needs the Accounting module and the View right.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetVoucherAttachmentFileQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }

    public Guid AttachmentId { get; init; }
}

public class GetVoucherAttachmentFileQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetVoucherAttachmentFileQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<VoucherAttachmentFileDto> Handle(GetVoucherAttachmentFileQuery request, CancellationToken cancellationToken)
    {
        var voucher = await VoucherAttachmentScope.RequireVoucherAsync(
            _context, _campusAccess, _tenant, request.SchoolId, request.VoucherId, AccessRight.View, cancellationToken);

        // Looked up within the voucher, so an attachment of another voucher is not found.
        var attachment = await _context.JournalEntryAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.JournalEntryId == voucher.Id && a.PublicId == request.AttachmentId, cancellationToken);
        Guard.Against.NotFound(request.AttachmentId, attachment);

        return new VoucherAttachmentFileDto(attachment.FileName, attachment.ContentType, attachment.Content);
    }
}
