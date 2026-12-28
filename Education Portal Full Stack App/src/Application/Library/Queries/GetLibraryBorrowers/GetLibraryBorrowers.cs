using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Library.Queries.GetLibraryBorrowers;

/// <summary>A person a copy can be lent to. Only the name and the public id, which is all the librarian needs to pick them.</summary>
public sealed record LibraryBorrowerDto(Guid Id, string Name);

/// <summary>
/// The people of a campus a copy can be lent to, students or staff (EDP-67). A person without any campus assignment is listed on
/// every campus. Needs the Library module and the Edit right on the campus, the same as lending.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Edit)]
public record GetLibraryBorrowersQuery
{
    public Guid CampusId { get; init; }

    public LibraryBorrowerType BorrowerType { get; init; }
}

public class GetLibraryBorrowersQueryValidator : AbstractValidator<GetLibraryBorrowersQuery>
{
    public GetLibraryBorrowersQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEmpty();
        RuleFor(q => q.BorrowerType).IsInEnum();
    }
}

public class GetLibraryBorrowersQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetLibraryBorrowersQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<LibraryBorrowerDto>> Handle(GetLibraryBorrowersQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Edit, cancellationToken);

        var students = request.BorrowerType == LibraryBorrowerType.Student;
        return await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.SchoolId == _tenant.SchoolId)
            .Where(u => students
                ? u.UserType == UserType.Student
                : u.UserType == UserType.Principal || u.UserType == UserType.Teacher || u.UserType == UserType.Staff)
            .Where(u => _context.UserCampuses.Any(c => c.UserDetailsId == u.Id && c.CampusId == campusId)
                || !_context.UserCampuses.Any(c => c.UserDetailsId == u.Id))
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Select(u => new LibraryBorrowerDto(u.PublicId, u.FirstName + " " + u.LastName))
            .ToListAsync(cancellationToken);
    }
}
