using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;

/// <summary>
/// The school's admission enquiries, newest first, on the campuses the user may view. Every filter is optional and they combine:
/// a search on the child's or parent's name or the phone, one campus, grade, status or channel, and a submitted-date range.
/// Needs the Admissions module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetAdmissionEnquiriesQuery
{
    public const int SearchMaxLength = 100;

    public string? Search { get; init; }
    public Guid? CampusId { get; init; }
    public ClassLevel? Level { get; init; }
    public EnquiryStatus? Status { get; init; }
    public EnquiryChannel? Channel { get; init; }
    public DateOnly? SubmittedFrom { get; init; }
    public DateOnly? SubmittedTo { get; init; }
}

public class GetAdmissionEnquiriesQueryValidator : AbstractValidator<GetAdmissionEnquiriesQuery>
{
    public GetAdmissionEnquiriesQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(GetAdmissionEnquiriesQuery.SearchMaxLength);
        RuleFor(q => q.SubmittedTo)
            .GreaterThanOrEqualTo(q => q.SubmittedFrom!.Value)
            .When(q => q.SubmittedFrom is not null && q.SubmittedTo is not null);
    }
}

public class GetAdmissionEnquiriesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetAdmissionEnquiriesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<AdmissionEnquiryDto>> Handle(GetAdmissionEnquiriesQuery request, CancellationToken cancellationToken)
    {
        // null means every campus; otherwise only the campuses the user may view (fails closed on an empty set).
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Admissions, AccessRight.View, cancellationToken);

        var query = _context.AdmissionEnquiries.AsNoTracking().AsQueryable();
        if (allowed is not null)
        {
            var campusIds = allowed.ToList();
            query = query.Where(e => campusIds.Contains(e.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            query = query.Where(e => e.CampusId == campusId);
        }

        if (request.Level is { } level)
        {
            query = query.Where(e => e.Level == level);
        }

        if (request.Status is { } status)
        {
            query = query.Where(e => e.Status == status);
        }

        if (request.Channel is { } channel)
        {
            query = query.Where(e => e.Channel == channel);
        }

        if (request.SubmittedFrom is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(e => e.SubmittedAt >= start);
        }

        if (request.SubmittedTo is { } to)
        {
            var endExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(e => e.SubmittedAt < endExclusive);
        }

        var search = request.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            // Case-insensitive contains on the child's name, the parent's name and the phone. EF Core parameterises the text.
            query = query.Where(e =>
                e.ChildName.ToLower().Contains(search) ||
                e.ParentName.ToLower().Contains(search) ||
                e.Phone.Contains(search));
        }

        return await (
            from e in query
            join campus in _context.Campuses.AsNoTracking() on e.CampusId equals campus.Id
            orderby e.SubmittedAt descending
            select new AdmissionEnquiryDto(
                e.PublicId,
                campus.PublicId,
                e.Level,
                e.Channel,
                e.Status,
                e.ChildName,
                e.ParentName,
                e.Phone,
                e.Email,
                e.Message,
                e.SubmittedAt,
                e.ContactedAt,
                e.ClosedAt))
            .ToListAsync(cancellationToken);
    }
}
