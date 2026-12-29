using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.StudentImport.Commands.PreviewStudentImport;

/// <summary>
/// Checks an Excel file of students for one campus without saving anything (EDP-32, step 2 of the wizard). Returns the
/// number of rows, how many are valid and every error with its row and column. Needs the Students module and the Create
/// right, and the campus.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Create)]
public record PreviewStudentImportCommand
{
    public Guid CampusId { get; init; }

    /// <summary>The .xlsx file, read into memory by the controller.</summary>
    public byte[] Content { get; init; } = [];
}

public class PreviewStudentImportCommandValidator : AbstractValidator<PreviewStudentImportCommand>
{
    public PreviewStudentImportCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Content).NotEmpty()
            .Must(content => content.Length <= StudentImportColumns.MaximumFileBytes)
            .WithMessage(_ => string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentImportFileTooLarge, StudentImportColumns.MaximumFileBytes / (1024 * 1024)));
    }
}

public class PreviewStudentImportCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IStudentWorkbook _workbook;
    private readonly TimeProvider _timeProvider;
    private readonly OpeningArrearsAccess _arrearsAccess;

    public PreviewStudentImportCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IStudentWorkbook workbook, TimeProvider timeProvider, OpeningArrearsAccess arrearsAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _workbook = workbook;
        _timeProvider = timeProvider;
        _arrearsAccess = arrearsAccess;
    }

    public async Task<StudentImportPreviewDto> Handle(PreviewStudentImportCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, cancellationToken);

        var rows = _workbook.ReadRows(request.Content);
        var (_, decimals) = await SchoolCurrency.FindAsync(_context, _tenant.SchoolId, cancellationToken);
        var arrears = new ImportOpeningArrears(await _arrearsAccess.IsAllowedAsync(_tenant.SchoolId, campusId, cancellationToken), decimals);
        var plan = await StudentImportPlanner.PlanAsync(_context, _tenant.SchoolId, campusId, rows, _timeProvider, arrears, cancellationToken);
        return new StudentImportPreviewDto(plan.TotalRows, plan.Students.Count, plan.Errors);
    }
}
