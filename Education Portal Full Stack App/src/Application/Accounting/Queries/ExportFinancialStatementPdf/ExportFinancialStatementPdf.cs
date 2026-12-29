using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Accounting.Queries.ExportFinancialStatementPdf;

/// <summary>
/// Exports a financial statement as a PDF (EDP-47): the same rows and totals as the statement screen. Needs the Accounting module
/// and the export right.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Export)]
public record ExportFinancialStatementPdfQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    public FinancialStatementKind Kind { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}

public class ExportFinancialStatementPdfQueryValidator : AbstractValidator<ExportFinancialStatementPdfQuery>
{
    public ExportFinancialStatementPdfQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.From).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage(_ => ValidationMessages.StatementPeriodInvalid);
    }
}

public class ExportFinancialStatementPdfQueryHandler
{
    private readonly GetFinancialStatementQueryHandler _statement;
    private readonly IFinancialStatementPdfRenderer _renderer;

    public ExportFinancialStatementPdfQueryHandler(GetFinancialStatementQueryHandler statement, IFinancialStatementPdfRenderer renderer)
    {
        _statement = statement;
        _renderer = renderer;
    }

    public async Task<byte[]> Handle(ExportFinancialStatementPdfQuery request, CancellationToken cancellationToken)
    {
        var statement = await _statement.Handle(new GetFinancialStatementQuery
        {
            SchoolId = request.SchoolId,
            CampusId = request.CampusId,
            Kind = request.Kind,
            From = request.From,
            To = request.To,
        }, cancellationToken);
        return _renderer.Render(statement);
    }
}
