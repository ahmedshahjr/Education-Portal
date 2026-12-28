using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentImport.Queries.GetStudentImportTemplate;

/// <summary>The blank Excel template for the student import: the column names and one example row. Needs the Students module and the Export right.</summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Export)]
public record GetStudentImportTemplateQuery;

public class GetStudentImportTemplateQueryHandler
{
    private readonly IStudentWorkbook _workbook;

    public GetStudentImportTemplateQueryHandler(IStudentWorkbook workbook)
    {
        _workbook = workbook;
    }

    public Task<byte[]> Handle(GetStudentImportTemplateQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(_workbook.CreateTemplate());
    }
}
