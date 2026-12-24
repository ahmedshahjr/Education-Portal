using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentStatusChanges.Common;

/// <summary>
/// What still stops a student from leaving the school (EDP-30): library books on loan, school assets still held and fees still
/// owed. The counts are read through the tenant-filtered context, so another school's items never count.
/// </summary>
public sealed record StudentLeavingBlockersDto(int OpenLibraryLoans, int HeldAssets, decimal FeesOutstanding)
{
    /// <summary>True only when nothing blocks the student.</summary>
    public bool CanLeave => OpenLibraryLoans == 0 && HeldAssets == 0 && FeesOutstanding == 0m;
}

/// <summary>Reads the blockers of one student. Used by the withdrawal check and by the clearance screen, so both agree.</summary>
public static class StudentLeavingBlockers
{
    public static async Task<StudentLeavingBlockersDto> ReadAsync(IApplicationDbContext context, int userDetailsId, CancellationToken cancellationToken)
    {
        var openLoans = await context.LibraryLoans.CountAsync(l => l.BorrowerUserDetailsId == userDetailsId && l.ReturnDate == null, cancellationToken);
        var heldAssets = await context.AssetCustodyLogs.CountAsync(l => l.UserDetailsId == userDetailsId && l.ReturnedOn == null, cancellationToken);
        var owed = await context.FeeInvoices
            .Where(i => i.StudentUserDetailsId == userDetailsId && i.Status != FeeInvoiceStatus.Voided)
            .SumAsync(i => i.Balance, cancellationToken);

        return new StudentLeavingBlockersDto(openLoans, heldAssets, owed);
    }
}
