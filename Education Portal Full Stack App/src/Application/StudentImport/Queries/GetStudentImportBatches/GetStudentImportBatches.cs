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
/// campus must be one the user may view, or the request is refused.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetStudentImportBatchesQuery
{
    public const int MaximumBatches = 200;

    /// <summary>Only the imports of this campus. Optional.</summary>
    public Guid? CampusId { get; init; }
}

public class GetStudentImportBatchesQueryValidator : AbstractValidator<GetStudentImportBatchesQuery>
{
    public GetStudentImportBatchesQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
    }
}

public class GetStudentImportBatchesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetStudentImportBatchesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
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

        return await _context.StudentImportBatches
            .AsNoTracking()
            .Where(b => b.SchoolId == schoolId)
            .Where(b => allowed == null || allowed.Contains(b.CampusId))
            .Where(b => requestedCampusId == null || b.CampusId == requestedCampusId)
            .Join(_context.Campuses, b => b.CampusId, c => c.Id, (b, c) => new { b, c.PublicId })
            .OrderByDescending(x => x.b.Created)
            .Take(GetStudentImportBatchesQuery.MaximumBatches)
            .Select(x => new StudentImportBatchDto(
                x.b.PublicId,
                x.PublicId,
                x.b.Created,
                x.b.TotalRows,
                x.b.ImportedCount,
                x.b.ErrorCount,
                x.b.Outcome))
            .ToListAsync(cancellationToken);
    }
}
