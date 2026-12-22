using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Builds the defaulter aging report (EDP-42) for the campuses given. An invoice counts when it is not voided, still has a
/// balance, and its due date is before today. Shared by the report and its CSV export so both show the same numbers.
/// </summary>
public static class FeeAgingReportBuilder
{
    public const string Bucket1To30 = "1-30";
    public const string Bucket31To60 = "31-60";
    public const string Bucket61To90 = "61-90";
    public const string Bucket91Plus = "91+";

    public static string BucketFor(int daysPastDue) => daysPastDue switch
    {
        <= 30 => Bucket1To30,
        <= 60 => Bucket31To60,
        <= 90 => Bucket61To90,
        _ => Bucket91Plus,
    };

    public static async Task<FeeAgingReportDto> BuildAsync(
        IApplicationDbContext context,
        IReadOnlyCollection<int>? allowedCampusIds,
        int? campusId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var query = context.FeeInvoices.AsNoTracking()
            .Where(i => i.Status != FeeInvoiceStatus.Voided && i.Balance > 0m && i.DueDate < today);

        if (allowedCampusIds is not null)
        {
            query = query.Where(i => allowedCampusIds.Contains(i.CampusId));
        }

        if (campusId is { } id)
        {
            query = query.Where(i => i.CampusId == id);
        }

        var invoices = await (
            from i in query
            join c in context.Campuses.AsNoTracking() on i.CampusId equals c.Id
            select new { i.PublicId, i.Number, CampusPublicId = c.PublicId, i.DueDate, i.Balance })
            .ToListAsync(cancellationToken);

        var rows = invoices
            .Select(i =>
            {
                var days = today.DayNumber - i.DueDate.DayNumber;
                return new FeeAgingRowDto(i.PublicId, i.Number, i.CampusPublicId, i.DueDate, days, i.Balance, BucketFor(days));
            })
            .OrderByDescending(r => r.DaysPastDue)
            .ThenBy(r => r.InvoiceNumber, StringComparer.Ordinal)
            .ToList();

        var buckets = new[] { Bucket1To30, Bucket31To60, Bucket61To90, Bucket91Plus }
            .Select(b => new FeeAgingBucketDto(
                b,
                rows.Count(r => r.Bucket == b),
                rows.Where(r => r.Bucket == b).Sum(r => r.Balance)))
            .ToList();

        return new FeeAgingReportDto(buckets, rows);
    }
}
