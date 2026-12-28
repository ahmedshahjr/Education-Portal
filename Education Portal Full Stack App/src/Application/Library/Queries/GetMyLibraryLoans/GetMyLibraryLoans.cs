using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Library.Queries.GetMyLibraryLoans;

/// <summary>One book the signed-in person borrowed. <see cref="ReturnedOn"/> is null while they still have it.</summary>
public sealed record MyLibraryLoanDto(string Title, string Author, DateOnly BorrowedOn, DateOnly DueDate, DateOnly? ReturnedOn, decimal Fine);

/// <summary>
/// The signed-in person's own library loans (EDP-67), newest first. Needs the Library module. No right in it is asked for: a person
/// only ever reads their own loans.
/// </summary>
[Authorize(Module = ModuleCode.Library)]
public record GetMyLibraryLoansQuery
{
    /// <summary>The most loans returned.</summary>
    public const int MaxLoans = 100;
}

public class GetMyLibraryLoansQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyLibraryLoansQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyLibraryLoanDto>> Handle(GetMyLibraryLoansQuery request, CancellationToken cancellationToken)
    {
        // An account with no linked person (for example the school administrator's own) has borrowed nothing.
        if (_user.Id is null || await _identityService.FindPersonIdOfAccountAsync(_user.Id) is not { } personId)
        {
            return [];
        }

        return await (
            from loan in _context.LibraryLoans.AsNoTracking()
            join copy in _context.LibraryBookCopies.AsNoTracking() on loan.CopyId equals copy.Id
            join book in _context.LibraryBooks.AsNoTracking() on copy.LibraryBookId equals book.Id
            where loan.BorrowerUserDetailsId == personId
            orderby loan.IssueDate descending, loan.Id descending
            select new MyLibraryLoanDto(book.Title, book.Author, loan.IssueDate, loan.DueDate, loan.ReturnDate, loan.FineAmount))
            .Take(GetMyLibraryLoansQuery.MaxLoans)
            .ToListAsync(cancellationToken);
    }
}
