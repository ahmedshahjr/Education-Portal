using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Queries.GetVoucherAttachments;

/// <summary>The support documents of one voucher, oldest first (EDP-90). Needs the Accounting module and the View right.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.View)]
public record GetVoucherAttachmentsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }
}

public class GetVoucherAttachmentsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetVoucherAttachmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<VoucherAttachmentDto>> Handle(GetVoucherAttachmentsQuery request, CancellationToken cancellationToken)
    {
        var voucher = await VoucherAttachmentScope.RequireVoucherAsync(
            _context, _campusAccess, _tenant, request.SchoolId, request.VoucherId, AccessRight.View, cancellationToken);

        return await _context.JournalEntryAttachments
            .AsNoTracking()
            .Where(a => a.JournalEntryId == voucher.Id)
            .OrderBy(a => a.Created)
            .Select(a => new VoucherAttachmentDto(a.PublicId, a.FileName, a.ContentType, a.SizeBytes))
            .ToListAsync(cancellationToken);
    }
}
