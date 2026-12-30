using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The voucher an attachment request names, with the school and campus checks every attachment use case makes (EDP-90).</summary>
public static class VoucherAttachmentScope
{
    /// <summary>The voucher, when it is the school's and the user has the right on its campus. Another school's voucher is a 404.</summary>
    public static async Task<JournalEntry> RequireVoucherAsync(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        Guid? schoolPublicId,
        Guid voucherId,
        AccessRight right,
        CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(context, tenant, schoolPublicId, cancellationToken);
        var entry = await context.JournalEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.SchoolId == schoolId && e.PublicId == voucherId, cancellationToken);
        Guard.Against.NotFound(voucherId, entry);

        await campusAccess.EnsureCampusAsync(entry.CampusId, ModuleCode.Accounting, right, cancellationToken);
        return entry;
    }
}
