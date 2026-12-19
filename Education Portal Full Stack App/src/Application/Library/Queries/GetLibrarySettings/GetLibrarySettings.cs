using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Library.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Library.Queries.GetLibrarySettings;

/// <summary>The library's circulation rules of the school, with the defaults where it has not changed them. Needs the Library module and the View right.</summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.View)]
public record GetLibrarySettingsQuery;

public record LibrarySettingsDto(int MaxStudentLoans, int MaxStaffLoans, int LoanDays, decimal DailyFine, decimal FineCap);

public class GetLibrarySettingsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetLibrarySettingsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<LibrarySettingsDto> Handle(GetLibrarySettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await LibrarySettingsLookup.ForSchoolAsync(_context, _tenant.SchoolId, cancellationToken);
        return new LibrarySettingsDto(settings.MaxStudentLoans, settings.MaxStaffLoans, settings.LoanDays, settings.DailyFine, settings.FineCap);
    }
}
