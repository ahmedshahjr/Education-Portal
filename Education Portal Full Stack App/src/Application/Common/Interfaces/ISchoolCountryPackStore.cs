using EducationPortal.Application.CountryPacks.Common;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Keeps each school's bound country pack for a short time, so the pack read on every screen does not query the database
/// each time. Whatever changes a school's country calls <see cref="Invalidate"/>. Entries also expire on their own, which
/// bounds how stale another server instance's copy can be. A school with no pack is cached as <c>null</c>.
/// </summary>
public interface ISchoolCountryPackStore
{
    /// <summary>The school's pack: the cached copy, or <paramref name="load"/> when there is none.</summary>
    Task<SchoolCountryPackDto?> GetAsync(int schoolId, Func<CancellationToken, Task<SchoolCountryPackDto?>> load, CancellationToken cancellationToken);

    /// <summary>Forgets one school's pack; the next read loads it again.</summary>
    void Invalidate(int schoolId);

    /// <summary>Forgets every school's pack, for example when the database is reset.</summary>
    void InvalidateAll();
}
