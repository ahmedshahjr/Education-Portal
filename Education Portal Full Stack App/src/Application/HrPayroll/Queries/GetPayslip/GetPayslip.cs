using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Queries.GetPayslip;

/// <summary>
/// The payslip of one staff member in an approved payroll run (EDP-59). Only an approved run has payslips, because a draft
/// can still change. Needs the HR &amp; Payroll module and the View right on the run's campus.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetPayslipQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The payroll run's public id.</summary>
    public Guid RunId { get; init; }

    /// <summary>The staff member's public id (the person paid in the run).</summary>
    public Guid StaffId { get; init; }
}

/// <summary>The content of a payslip. Rendered to a document by the Infrastructure layer; nothing here is formatted.</summary>
public sealed record PayslipDto(
    string SchoolName,
    string CampusName,
    string StaffName,
    DateOnly BillingMonth,
    decimal Basic,
    decimal Allowances,
    decimal UnpaidLeave,
    decimal LoanDeductions,
    decimal StatutoryDeductions,
    decimal NetPay,
    DateTimeOffset? ApprovedAt);

public class GetPayslipQueryValidator : AbstractValidator<GetPayslipQuery>
{
    public GetPayslipQueryValidator()
    {
        RuleFor(q => q.RunId).NotEmpty();
        RuleFor(q => q.StaffId).NotEmpty();
    }
}

public class GetPayslipQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetPayslipQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<PayslipDto> Handle(GetPayslipQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var runId = await _context.PayrollRuns.Where(r => r.SchoolId == schoolId).ResolveIdAsync(request.RunId, cancellationToken);
        var run = await _context.PayrollRuns
            .AsNoTracking()
            .Include("_lines")
            .FirstAsync(r => r.Id == runId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(run.CampusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        if (!run.IsLocked)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.RunId), ValidationMessages.PayslipRunNotApproved)]);
        }

        var staffId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StaffId, cancellationToken);
        var line = run.Lines.SingleOrDefault(l => l.UserDetailsId == staffId)
            ?? throw new NotFoundException(request.StaffId.ToString(), nameof(PayrollLine));

        var names = await (
            from staff in _context.UserDetails.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on run.CampusId equals campus.Id
            join school in _context.Schools.AsNoTracking() on schoolId equals school.Id
            where staff.Id == staffId
            select new { staff.FirstName, staff.LastName, CampusName = campus.Name, SchoolName = school.Name })
            .SingleAsync(cancellationToken);

        return new PayslipDto(
            names.SchoolName,
            names.CampusName,
            $"{names.FirstName} {names.LastName}",
            run.BillingMonth,
            line.Basic,
            line.Allowances,
            line.UnpaidLeave,
            line.LoanDeductions,
            line.StatutoryDeductions,
            line.NetPay,
            run.ApprovedAt);
    }
}
