using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Queries.GetExitClearances;

/// <summary>
/// The exits of the school on the campuses the user may view, newest first (EDP-54). Optional campus and status filters. Needs
/// the HR &amp; Payroll module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetExitClearancesQuery
{
    /// <summary>Only the exits of this campus (campus public id). Refused when the user may not view it.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only the exits in this status.</summary>
    public ExitClearanceStatus? Status { get; init; }
}

/// <summary>One department's sign-off: whether it has cleared, when, and its remarks.</summary>
public sealed record DepartmentClearanceDto(bool Cleared, DateTimeOffset? ClearedAt, string? Remarks);

/// <summary>An exit with its three department sign-offs.</summary>
public sealed record ExitClearanceDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    Guid CampusId,
    ExitType Type,
    DateOnly ExitDate,
    ExitClearanceStatus Status,
    DepartmentClearanceDto Library,
    DepartmentClearanceDto Inventory,
    DepartmentClearanceDto Loans,
    DateTimeOffset? CompletedAt);

public class GetExitClearancesQueryValidator : AbstractValidator<GetExitClearancesQuery>
{
    public GetExitClearancesQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Status).IsInEnum().When(q => q.Status is not null);
    }
}

public class GetExitClearancesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetExitClearancesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ExitClearanceDto>> Handle(GetExitClearancesQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        var rows = await (
            from exit in _context.ExitClearances.AsNoTracking()
            join staff in _context.UserDetails.AsNoTracking() on exit.StaffUserDetailsId equals staff.Id
            join campus in _context.Campuses.AsNoTracking() on exit.CampusId equals campus.Id
            join profile in _context.StaffProfiles.AsNoTracking() on staff.Id equals profile.UserDetailsId into profiles
            from profile in profiles.DefaultIfEmpty()
            where allowed == null || allowed.Contains(exit.CampusId)
            where requestedCampusId == null || exit.CampusId == requestedCampusId
            orderby exit.ExitDate descending
            select new
            {
                exit,
                StaffId = staff.PublicId,
                staff.FirstName,
                staff.LastName,
                EmployeeCode = profile == null ? string.Empty : profile.EmployeeCode,
                CampusId = campus.PublicId,
            }).ToListAsync(cancellationToken);

        var result = rows.Select(r => new ExitClearanceDto(
                r.exit.PublicId,
                r.StaffId,
                $"{r.FirstName} {r.LastName}",
                r.EmployeeCode,
                r.CampusId,
                r.exit.Type,
                r.exit.ExitDate,
                r.exit.Status,
                new DepartmentClearanceDto(r.exit.LibraryClearedAt is not null, r.exit.LibraryClearedAt, r.exit.LibraryRemarks),
                new DepartmentClearanceDto(r.exit.InventoryClearedAt is not null, r.exit.InventoryClearedAt, r.exit.InventoryRemarks),
                new DepartmentClearanceDto(r.exit.LoansClearedAt is not null, r.exit.LoansClearedAt, r.exit.LoansRemarks),
                r.exit.CompletedAt))
            .Where(e => request.Status is null || e.Status == request.Status)
            .ToList();

        return result;
    }
}
