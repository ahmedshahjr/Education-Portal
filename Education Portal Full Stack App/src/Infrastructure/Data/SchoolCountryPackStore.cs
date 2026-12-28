using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.CountryPacks.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace EducationPortal.Infrastructure.Data;

/// <inheritdoc cref="ISchoolCountryPackStore"/>
/// <remarks>
/// An in-memory cache per server instance. Only the pack's code, name, version and the rule summaries are cached, never
/// personal data. A read that races an invalidation can re-cache the old pack for at most <see cref="TimeToLive"/>.
/// </remarks>
public sealed class SchoolCountryPackStore : ISchoolCountryPackStore
{
    public static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly object _gate = new();
    private CancellationTokenSource _allEntries = new();

    public SchoolCountryPackStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public async Task<SchoolCountryPackDto?> GetAsync(int schoolId, Func<CancellationToken, Task<SchoolCountryPackDto?>> load, CancellationToken cancellationToken)
    {
        var key = Key(schoolId);

        if (_cache.TryGetValue(key, out SchoolCountryPackDto? cached))
        {
            return cached;
        }

        var allEntries = CurrentToken();
        var loaded = await load(cancellationToken);

        using var entry = _cache.CreateEntry(key);
        entry.Value = loaded;
        entry.AbsoluteExpirationRelativeToNow = TimeToLive;
        entry.AddExpirationToken(allEntries);

        return loaded;
    }

    public void Invalidate(int schoolId) => _cache.Remove(Key(schoolId));

    public void InvalidateAll()
    {
        CancellationTokenSource old;
        lock (_gate)
        {
            old = _allEntries;
            _allEntries = new CancellationTokenSource();
        }

        old.Cancel();
        old.Dispose();
    }

    private CancellationChangeToken CurrentToken()
    {
        lock (_gate)
        {
            return new CancellationChangeToken(_allEntries.Token);
        }
    }

    private static string Key(int schoolId) => $"country-pack:{schoolId}";
}
