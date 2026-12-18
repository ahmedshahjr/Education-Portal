using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;

/// <summary>
/// The content of the No-Dues certificate of a staff exit (EDP-54): the school, the person, and what each department signed.
/// Only an exit whose three departments have all cleared has a certificate. Needs the HR &amp; Payroll module and the View right
/// on the exit's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetNoDuesCertificateQuery
{
    /// <summary>The exit's public id.</summary>
    public Guid ExitId { get; init; }
}

public sealed record NoDuesDepartmentLine(ExitDepartment Department, bool Cleared, DateTimeOffset? ClearedAt, string? Remarks);

/// <summary>The certificate content. Rendered to a document by the Infrastructure layer; nothing here is formatted.</summary>
public sealed record NoDuesCertificateDto(
    string SchoolName,
    string CampusName,
    string StaffName,
    ExitType Type,
    DateOnly ExitDate,
    IReadOnlyList<NoDuesDepartmentLine> Departments,
    DateTimeOffset? CompletedAt);

public class GetNoDuesCertificateQueryValidator : AbstractValidator<GetNoDuesCertificateQuery>
{
    public GetNoDuesCertificateQueryValidator()
    {
        RuleFor(q => q.ExitId).NotEmpty();
    }
}

public class GetNoDuesCertificateQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetNoDuesCertificateQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<NoDuesCertificateDto> Handle(GetNoDuesCertificateQuery request, CancellationToken cancellationToken)
    {
        var exitId = await _context.ExitClearances.ResolveIdAsync(request.ExitId, cancellationToken);
        var exit = await _context.ExitClearances.AsNoTracking().FirstAsync(e => e.Id == exitId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(exit.CampusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        if (!exit.AllDepartmentsCleared)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.ExitId), ValidationMessages.ExitDepartmentsNotCleared)]);
        }

        var names = await (
            from staff in _context.UserDetails.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on exit.CampusId equals campus.Id
            join school in _context.Schools.AsNoTracking() on exit.SchoolId equals school.Id
            where staff.Id == exit.StaffUserDetailsId
            select new { staff.FirstName, staff.LastName, CampusName = campus.Name, SchoolName = school.Name })
            .SingleAsync(cancellationToken);

        return new NoDuesCertificateDto(
            names.SchoolName,
            names.CampusName,
            $"{names.FirstName} {names.LastName}",
            exit.Type,
            exit.ExitDate,
            [
                new NoDuesDepartmentLine(ExitDepartment.Library, exit.LibraryClearedAt is not null, exit.LibraryClearedAt, exit.LibraryRemarks),
                new NoDuesDepartmentLine(ExitDepartment.Inventory, exit.InventoryClearedAt is not null, exit.InventoryClearedAt, exit.InventoryRemarks),
                new NoDuesDepartmentLine(ExitDepartment.Loans, exit.LoansClearedAt is not null, exit.LoansClearedAt, exit.LoansRemarks),
            ],
            exit.CompletedAt);
    }
}
