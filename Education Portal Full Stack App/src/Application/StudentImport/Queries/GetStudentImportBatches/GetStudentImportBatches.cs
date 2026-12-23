using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentImport.Queries.GetStudentImportBatches;

/// <summary>
/// The history of student imports (EDP-32), newest first: every commit on a campus the user may view, with its counts and
/// outcome. Shows at most <see cref="MaximumBatches"/> rows. Needs the Students module with the View right. The optional
/// campus must be one the user may view, or the request is refused. The optional outcome and imported-date range narrow
/// the list; the dates are UTC days, inclusive.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentImportBatchesQuery
{
    public const int MaximumBatches = 200;

    /// <summary>Only the imports of this campus. Optional.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only imports that ended this way (Imported or Refused). Optional.</summary>
    public StudentImportOutcome? Outcome { get; init; }

    /// <summary>Only imports made on or after this UTC day. Optional.</summary>
    public DateOnly? ImportedFrom { get; init; }

    /// <summary>Only imports made on or before this UTC day. Optional.</summary>
    public DateOnly? ImportedTo { get; init; }
}

public class GetStudentImportBatchesQueryValidator : AbstractValidator<GetStudentImportBatchesQuery>
{
    public GetStudentImportBatchesQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Outcome).Must(o => o is null || Enum.IsDefined(o.Value));
        RuleFor(q => q.ImportedTo)
            .GreaterThanOrEqualTo(q => q.ImportedFrom!.Value)
            .When(q => q.ImportedFrom is not null && q.ImportedTo is not null)
            .WithMessage(_ => ValidationMessages.DateRangeInvalid);
    }
}

public class GetStudentImportBatchesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IIdentityService _identityService;

    public GetStudentImportBatchesQueryHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IIdentityService identityService)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _identityService = identityService;
    }

    public async Task<IReadOnlyList<StudentImportBatchDto>> Handle(GetStudentImportBatchesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        // null means every campus: the school's administrators and the master tenant.
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Students, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        DateTimeOffset? from = request.ImportedFrom is { } day
            ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : null;
        DateTimeOffset? untilExclusive = request.ImportedTo is { } lastDay
            ? new DateTimeOffset(lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : null;

        var rows = await _context.StudentImportBatches
            .AsNoTracking()
            .Where(b => b.SchoolId == schoolId)
            .Where(b => allowed == null || allowed.Contains(b.CampusId))
            .Where(b => requestedCampusId == null || b.CampusId == requestedCampusId)
            .Where(b => request.Outcome == null || b.Outcome == request.Outcome)
            .Where(b => from == null || b.Created >= from)
            .Where(b => untilExclusive == null || b.Created < untilExclusive)
            .Join(_context.Campuses, b => b.CampusId, c => c.Id, (b, c) => new { b, c.PublicId })
            .OrderByDescending(x => x.b.Created)
            .Take(GetStudentImportBatchesQuery.MaximumBatches)
            .Select(x => new
            {
                BatchId = x.b.PublicId,
                CampusId = x.PublicId,
                ImportedAt = x.b.Created,
                x.b.TotalRows,
                x.b.ImportedCount,
                x.b.ErrorCount,
                x.b.Outcome,
                UploadedById = x.b.CreatedBy,
            })
            .ToListAsync(cancellationToken);

        // Each uploader's name is looked up once per request, not once per batch.
        var names = new Dictionary<string, string?>();
        var batches = new List<StudentImportBatchDto>(rows.Count);
        foreach (var row in rows)
        {
            string? uploadedBy = null;
            if (row.UploadedById is { } uploaderId && !names.TryGetValue(uploaderId, out uploadedBy))
            {
                uploadedBy = await _identityService.GetUserNameAsync(uploaderId);
                names[uploaderId] = uploadedBy;
            }

            batches.Add(new StudentImportBatchDto(
                row.BatchId,
                row.CampusId,
                row.ImportedAt,
                row.TotalRows,
                row.ImportedCount,
                row.ErrorCount,
                row.Outcome,
                uploadedBy));
        }

        return batches;
    }
}
