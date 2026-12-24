using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Queries.GetSchoolDocuments;

/// <summary>
/// The school's admissions document checklist, by name (EDP-29). Needs the Admissions module and the View right. Another
/// school's documents are never listed: the query is tenant-filtered.
/// </summary>
[Authorize(Module = ModuleCode.Admissions, Right = AccessRight.View)]
public record GetSchoolDocumentsQuery;

/// <summary>One document on the school's checklist.</summary>
public record SchoolDocumentDto(Guid Id, string Name, bool IsCritical);

public class GetSchoolDocumentsQueryHandler
{
    private readonly IApplicationDbContext _context;

    public GetSchoolDocumentsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<SchoolDocumentDto>> Handle(GetSchoolDocumentsQuery request, CancellationToken cancellationToken)
    {
        return await _context.SchoolDocuments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new SchoolDocumentDto(d.PublicId, d.Name, d.IsCritical))
            .ToListAsync(cancellationToken);
    }
}
