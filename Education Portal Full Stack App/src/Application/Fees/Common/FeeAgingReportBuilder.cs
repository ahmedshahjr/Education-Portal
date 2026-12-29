using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Builds the defaulter aging report (EDP-42) for the campuses given: one row per student, with the student's balance in each
/// bucket. An invoice counts when it is not voided and still has a balance. Its due date decides the bucket: not yet due (or due
/// today) is <c>current</c>, otherwise the days past due. Shared by the report and its CSV export so both show the same numbers.
/// </summary>
public static class FeeAgingReportBuilder
{
    public const string BucketCurrent = "current";
    public const string Bucket1To30 = "1-30";
    public const string Bucket31To60 = "31-60";
    public const string Bucket61Plus = "61+";

    public static string BucketFor(int daysPastDue) => daysPastDue switch
    {
        <= 30 => Bucket1To30,
        <= 60 => Bucket31To60,
        _ => Bucket61Plus,
    };

    public static async Task<FeeAgingReportDto> BuildAsync(
        IApplicationDbContext context,
        IReadOnlyCollection<int>? allowedCampusIds,
        int? campusId,
        FeeAgingFilter filter,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var query = context.FeeInvoices.AsNoTracking()
            .Where(i => i.Status != FeeInvoiceStatus.Voided && i.Balance > 0m);

        if (allowedCampusIds is not null)
        {
            query = query.Where(i => allowedCampusIds.Contains(i.CampusId));
        }

        if (campusId is { } id)
        {
            query = query.Where(i => i.CampusId == id);
        }

        if (filter.FirstDueDay is { } firstDay)
        {
            query = query.Where(i => i.DueDate >= firstDay);
        }

        if (filter.LastDueDay is { } lastDay)
        {
            query = query.Where(i => i.DueDate <= lastDay);
        }

        var sectionName = filter.SectionName;
        if (sectionName is not null)
        {
            // The invoice belongs to a student enrolled, for the invoice's year, in a class with a section of this name.
            query = query.Where(i => context.Enrolments.Any(e =>
                e.StudentUserDetailsId == i.StudentUserDetailsId
                && e.Status == EnrolmentStatus.Active
                && context.ClassOfferings.Any(o =>
                    o.Id == e.ClassOfferingId
                    && o.AcademicYear == i.AcademicYear
                    && o.CampusId == i.CampusId
                    && context.Sections.Any(sec => sec.ClassOfferingId == o.Id && sec.Name == sectionName))));
        }

        var open = await (
            from i in query
            join p in context.UserDetails.AsNoTracking() on i.StudentUserDetailsId equals p.Id
            select new
            {
                StudentId = p.PublicId,
                StudentInternalId = i.StudentUserDetailsId,
                StudentNumber = p.AdmissionNumber,
                StudentName = p.FirstName + " " + p.LastName,
                // The student's first active section in the invoice's year and campus, by name (no class or teacher detail).
                Section = (from e in context.Enrolments.AsNoTracking()
                           join o in context.ClassOfferings.AsNoTracking() on e.ClassOfferingId equals o.Id
                           join sec in context.Sections.AsNoTracking() on o.Id equals sec.ClassOfferingId
                           where e.StudentUserDetailsId == i.StudentUserDetailsId
                               && e.Status == EnrolmentStatus.Active
                               && o.AcademicYear == i.AcademicYear
                               && o.CampusId == i.CampusId
                           orderby sec.Name
                           select sec.Name).FirstOrDefault(),
                i.DueDate,
                i.Balance,
            })
            .ToListAsync(cancellationToken);

        var lastMethods = await LastPaymentMethodsAsync(context, open.Select(x => x.StudentInternalId).Distinct().ToList(), cancellationToken);

        if (filter.Method is { } method)
        {
            open = open.Where(x => lastMethods.TryGetValue(x.StudentInternalId, out var last) && last == method).ToList();
        }

        if (filter.BucketCode is { } bucketCode)
        {
            open = open.Where(x => BucketOf(x.DueDate, today) == bucketCode).ToList();
        }

        var buckets = new[] { BucketCurrent, Bucket1To30, Bucket31To60, Bucket61Plus }
            .Select(b => (Bucket: b, Items: open.Where(x => BucketOf(x.DueDate, today) == b).ToList()))
            .Select(b => new FeeAgingBucketDto(b.Bucket, b.Items.Count, b.Items.Sum(x => x.Balance)))
            .ToList();

        var rows = open
            .GroupBy(x => x.StudentId)
            .Select(g =>
            {
                var first = g.First();
                decimal Sum(string bucket) => g.Where(x => BucketOf(x.DueDate, today) == bucket).Sum(x => x.Balance);
                var current = Sum(BucketCurrent);
                var d1 = Sum(Bucket1To30);
                var d31 = Sum(Bucket31To60);
                var d61 = Sum(Bucket61Plus);
                var last = lastMethods.TryGetValue(first.StudentInternalId, out var method) ? method.ToString() : null;
                return new FeeAgingStudentRowDto(g.Key, first.StudentNumber, first.Section, current, d1, d31, d61, current + d1 + d31 + d61, last, first.StudentName);
            })
            .OrderBy(r => r.StudentNumber, StringComparer.Ordinal)
            .ToList();

        // The screen's handler adds the school's currency; the CSV export and the dashboard cards need only the numbers.
        return new FeeAgingReportDto(buckets, rows, CurrencyCode: null, CurrencyDecimals: 2);
    }

    /// <summary>The payment mode of each student's latest receipt (by received day, then id). Students with no receipt are absent.</summary>
    private static async Task<Dictionary<int, PaymentMethod>> LastPaymentMethodsAsync(
        IApplicationDbContext context,
        IReadOnlyCollection<int> studentIds,
        CancellationToken cancellationToken)
    {
        if (studentIds.Count == 0)
        {
            return new Dictionary<int, PaymentMethod>();
        }

        var receipts = await (
            from r in context.FeeReceipts.AsNoTracking()
            join i in context.FeeInvoices.AsNoTracking() on r.FeeInvoiceId equals i.Id
            where studentIds.Contains(i.StudentUserDetailsId)
            orderby r.ReceivedOn descending, r.Id descending
            select new { i.StudentUserDetailsId, r.Method })
            .ToListAsync(cancellationToken);

        return receipts
            .GroupBy(r => r.StudentUserDetailsId)
            .ToDictionary(g => g.Key, g => g.First().Method);
    }

    private static string BucketOf(DateOnly dueDate, DateOnly today) =>
        dueDate >= today ? BucketCurrent : BucketFor(today.DayNumber - dueDate.DayNumber);
}
