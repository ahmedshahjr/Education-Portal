using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.UpdateLibrarySettings;

/// <summary>
/// Saves the library's circulation rules for the school (EDP-20): loan limits per borrower type, the loan period and the overdue
/// fine with its cap. The rules apply to loans issued and returns recorded after the change. Needs the Library module and the Edit
/// right in the school. Audited.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Edit)]
public record UpdateLibrarySettingsCommand
{
    public int MaxStudentLoans { get; init; }

    public int MaxStaffLoans { get; init; }

    public int LoanDays { get; init; }

    public decimal DailyFine { get; init; }

    public decimal FineCap { get; init; }
}

public class UpdateLibrarySettingsCommandValidator : AbstractValidator<UpdateLibrarySettingsCommand>
{
    public UpdateLibrarySettingsCommandValidator()
    {
        RuleFor(c => c.MaxStudentLoans).InclusiveBetween(1, LibrarySettings.MaxLoanLimit).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.MaxStaffLoans).InclusiveBetween(1, LibrarySettings.MaxLoanLimit).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.LoanDays).InclusiveBetween(1, LibrarySettings.MaxLoanDays).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.DailyFine).InclusiveBetween(0m, LibrarySettings.MaxDailyFine).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.FineCap).InclusiveBetween(0m, LibrarySettings.MaxFineCap).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class UpdateLibrarySettingsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;

    public UpdateLibrarySettingsCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ISecurityAuditLog auditLog)
    {
        _context = context;
        _tenant = tenant;
        _auditLog = auditLog;
    }

    public async Task Handle(UpdateLibrarySettingsCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var settings = await _context.LibrarySettings.FirstOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken);
        if (settings is null)
        {
            settings = LibrarySettings.Defaults(schoolId);
            _context.LibrarySettings.Add(settings);
        }

        settings.Update(request.MaxStudentLoans, request.MaxStaffLoans, request.LoanDays, request.DailyFine, request.FineCap);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibrarySettings),
            targetId: schoolId.ToString(CultureInfo.InvariantCulture));
    }
}
