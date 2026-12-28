using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A title in the library catalogue (EDP-67, the table <c>LibraryBooks</c>). It belongs to a campus (<see cref="CampusId"/>) and to the
/// school, so campus access and the tenant filter apply. Its physical copies are <see cref="LibraryBookCopy"/> rows.
/// </summary>
public class LibraryBook : BaseAuditableEntity, ITenantOwned
{
    public const int IsbnMaxLength = 20;

    public const int TitleMaxLength = 200;

    public const int AuthorMaxLength = 200;

    public const int CategoryMaxLength = 50;

    public const int ShelfLocationMaxLength = 50;

    private LibraryBook()
    {
        // For EF Core.
        Title = string.Empty;
        Author = string.Empty;
        Category = string.Empty;
    }

    private LibraryBook(int schoolId, int campusId, string? isbn, string title, string author, string category, string? shelfLocation, decimal replacementCost)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Isbn = isbn;
        Title = title;
        Author = author;
        Category = category;
        ShelfLocation = shelfLocation;
        ReplacementCost = replacementCost;
    }

    /// <summary>Adds a title to a campus. Title, author and category are required; the replacement cost is zero or more.</summary>
    public static LibraryBook Add(int schoolId, int campusId, string? isbn, string title, string author, string category, string? shelfLocation, decimal replacementCost)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(author);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentOutOfRangeException.ThrowIfNegative(replacementCost);

        var cleanIsbn = string.IsNullOrWhiteSpace(isbn) ? null : isbn.Trim();
        var cleanShelf = string.IsNullOrWhiteSpace(shelfLocation) ? null : shelfLocation.Trim();
        var cleanTitle = title.Trim();
        var cleanAuthor = author.Trim();
        var cleanCategory = category.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cleanIsbn?.Length ?? 0, IsbnMaxLength, nameof(isbn));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cleanTitle.Length, TitleMaxLength, nameof(title));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cleanAuthor.Length, AuthorMaxLength, nameof(author));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cleanCategory.Length, CategoryMaxLength, nameof(category));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cleanShelf?.Length ?? 0, ShelfLocationMaxLength, nameof(shelfLocation));

        return new LibraryBook(schoolId, campusId, cleanIsbn, cleanTitle, cleanAuthor, cleanCategory, cleanShelf, replacementCost);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string? Isbn { get; private set; }

    public string Title { get; private set; }

    public string Author { get; private set; }

    public string Category { get; private set; }

    public string? ShelfLocation { get; private set; }

    /// <summary>What a lost copy costs, in the campus currency.</summary>
    public decimal ReplacementCost { get; private set; }
}
