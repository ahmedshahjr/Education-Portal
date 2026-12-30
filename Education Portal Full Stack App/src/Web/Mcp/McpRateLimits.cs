using System.Threading.RateLimiting;

namespace EducationPortal.Web.Mcp;

/// <summary>Calls a minute allowed per token, per school and in all, on this instance (ADR-029 section 7).</summary>
public sealed class McpRateLimits : IDisposable
{
    private readonly PartitionedRateLimiter<(Guid Token, int School)> _limiter;

    public McpRateLimits(IConfiguration configuration)
    {
        var perToken = configuration.GetValue("Mcp:Limits:PerToken", 60);
        var perSchool = configuration.GetValue("Mcp:Limits:PerSchool", 300);
        var global = configuration.GetValue("Mcp:Limits:Global", 1000);

        // The narrowest first, so a token over its own limit uses up nobody else's.
        _limiter = PartitionedRateLimiter.CreateChained(
            Limiter(key => $"token:{key.Token}", perToken),
            Limiter(key => $"school:{key.School}", perSchool),
            Limiter(_ => "global", global));
    }

    public bool TryAcquire(Guid tokenId, int schoolId) => _limiter.AttemptAcquire((tokenId, schoolId)).IsAcquired;

    public void Dispose() => _limiter.Dispose();

    private static PartitionedRateLimiter<(Guid Token, int School)> Limiter(Func<(Guid Token, int School), string> partition, int permits) =>
        PartitionedRateLimiter.Create<(Guid Token, int School), string>(key => RateLimitPartition.GetFixedWindowLimiter(
            partition(key),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
}
