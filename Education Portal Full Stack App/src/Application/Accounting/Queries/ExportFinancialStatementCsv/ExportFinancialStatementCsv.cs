using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Accounting.Queries.ExportFinancialStatementCsv;

/// <summary>
/// Exports a financial statement as CSV (EDP-47): the same rows and totals as the statement screen, read from posted vouchers only.
/// Needs the Accounting module and the export right; the statement itself is read with the statement handler.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Export)]
public record ExportFinancialStatementCsvQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    public FinancialStatementKind Kind { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}

public class ExportFinancialStatementCsvQueryValidator : AbstractValidator<ExportFinancialStatementCsvQuery>
{
    public ExportFinancialStatementCsvQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.From).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage(_ => ValidationMessages.StatementPeriodInvalid);
    }
}

public class ExportFinancialStatementCsvQueryHandler
{
    private readonly GetFinancialStatementQueryHandler _statement;

    public ExportFinancialStatementCsvQueryHandler(GetFinancialStatementQueryHandler statement)
    {
        _statement = statement;
    }

    public async Task<string> Handle(ExportFinancialStatementCsvQuery request, CancellationToken cancellationToken)
    {
        var statement = await _statement.Handle(new GetFinancialStatementQuery
        {
            SchoolId = request.SchoolId,
            CampusId = request.CampusId,
            Kind = request.Kind,
            From = request.From,
            To = request.To,
        }, cancellationToken);
        return StatementCsv.Build(statement);
    }
}
