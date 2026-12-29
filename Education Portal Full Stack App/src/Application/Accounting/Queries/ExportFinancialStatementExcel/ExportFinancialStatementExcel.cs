using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Accounting.Queries.ExportFinancialStatementExcel;

/// <summary>
/// Exports a financial statement as an Excel workbook (EDP-47): the same rows and totals as the statement screen, with amounts as
/// numbers. Needs the Accounting module and the export right.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Export)]
public record ExportFinancialStatementExcelQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus, or every campus the user may view when left out.</summary>
    public Guid? CampusId { get; init; }

    public FinancialStatementKind Kind { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}

public class ExportFinancialStatementExcelQueryValidator : AbstractValidator<ExportFinancialStatementExcelQuery>
{
    public ExportFinancialStatementExcelQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.From).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To).NotEmpty().WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage(_ => ValidationMessages.StatementPeriodInvalid);
    }
}

public class ExportFinancialStatementExcelQueryHandler
{
    private readonly GetFinancialStatementQueryHandler _statement;
    private readonly IFinancialStatementExcelWriter _writer;

    public ExportFinancialStatementExcelQueryHandler(GetFinancialStatementQueryHandler statement, IFinancialStatementExcelWriter writer)
    {
        _statement = statement;
        _writer = writer;
    }

    public async Task<byte[]> Handle(ExportFinancialStatementExcelQuery request, CancellationToken cancellationToken)
    {
        var statement = await _statement.Handle(new GetFinancialStatementQuery
        {
            SchoolId = request.SchoolId,
            CampusId = request.CampusId,
            Kind = request.Kind,
            From = request.From,
            To = request.To,
        }, cancellationToken);
        return _writer.Write(statement);
    }
}
