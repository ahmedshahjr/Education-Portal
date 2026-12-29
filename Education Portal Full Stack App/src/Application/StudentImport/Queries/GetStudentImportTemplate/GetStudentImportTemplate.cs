using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.StudentImport.Queries.GetStudentImportTemplate;

/// <summary>The blank Excel template for the student import: the column names and one example row. Needs the Students module and the Export right.</summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Export)]
public record GetStudentImportTemplateQuery;

public class GetStudentImportTemplateQueryHandler
{
    private readonly IStudentWorkbook _workbook;

    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetStudentImportTemplateQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, IStudentWorkbook workbook)
    {
        _context = context;
        _tenant = tenant;
        _workbook = workbook;
    }

    public async Task<byte[]> Handle(GetStudentImportTemplateQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var packCode = await _context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryPackCode)
            .SingleAsync(cancellationToken);

        // A document whose format is not confirmed is refused on import, so the template does not offer it.
        var documents = IdentityDocumentRules.ForCountryPack(packCode).Where(IdentityDocumentRules.IsFormatConfirmed).ToList();
        return _workbook.CreateTemplate(documents);
    }
}
