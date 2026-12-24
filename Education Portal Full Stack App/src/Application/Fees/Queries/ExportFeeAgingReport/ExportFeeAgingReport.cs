using System.Globalization;
using System.Text;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Queries.ExportFeeAgingReport;

/// <summary>
/// The defaulter aging report as CSV (EDP-42), the same rows as the report on screen. Needs the Fees module with the Export right.
/// Values that a spreadsheet would run as a formula are written with a leading apostrophe (SEC-INPUT, CSV injection).
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Export)]
public record ExportFeeAgingReportQuery
{
    public Guid? CampusId { get; init; }

    public string? Section { get; init; }

    public string? Bucket { get; init; }

    /// <summary>Only invoices due on or after this UTC day.</summary>
    public DateTimeOffset? DueFrom { get; init; }

    /// <summary>Only invoices due on or before this UTC day.</summary>
    public DateTimeOffset? DueTo { get; init; }

    public PaymentMethod? Method { get; init; }
}

public class ExportFeeAgingReportQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _clock;

    public ExportFeeAgingReportQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _clock = clock;
    }

    public async Task<string> Handle(ExportFeeAgingReportQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Fees, AccessRight.Export, cancellationToken);
        int? campusId = request.CampusId is { } publicId
            ? await _context.Campuses.ResolveIdAsync(publicId, cancellationToken)
            : null;

        var report = await FeeAgingReportBuilder.BuildAsync(_context, allowed, campusId, new FeeAgingFilter(request.Section, request.Bucket, request.DueFrom, request.DueTo, request.Method), DataLockRules.Today(_clock), cancellationToken);

        var csv = new StringBuilder();
        csv.Append("Student number,Section,Current,1-30,31-60,61+,Total\r\n");
        foreach (var row in report.Rows)
        {
            csv.Append(string.Join(',',
                CsvValue(row.StudentNumber ?? string.Empty),
                CsvValue(row.Section ?? string.Empty),
                Amount(row.Current),
                Amount(row.Overdue1To30),
                Amount(row.Overdue31To60),
                Amount(row.Overdue61Plus),
                Amount(row.Total)));
            csv.Append("\r\n");
        }

        return csv.ToString();
    }

    private static string Amount(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Quotes a text value and stops a leading formula character from running in a spreadsheet.</summary>
    public static string CsvValue(string value)
    {
        var safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return safe.Contains(',') || safe.Contains('"') || safe.Contains('\n') || safe.Contains('\r')
            ? "\"" + safe.Replace("\"", "\"\"") + "\""
            : safe;
    }
}
