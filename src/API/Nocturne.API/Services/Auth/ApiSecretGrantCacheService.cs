using Microsoft.Extensions.Caching.Memory;
using Nocturne.API.Middleware.Handlers;
using Nocturne.Core.Contracts.Auth;
using Nocturne.Core.Models.Authorization;

namespace Nocturne.API.Services.Auth;

/// <summary>
/// Caches the api-secret (or <c>noc_</c> token) hash to direct-grant resolution per tenant, so the
/// authenticated hot path does not run a database query per request. This is what lets one instance
/// absorb many concurrent bulk importers: without it, every POST resolves the grant with its own
/// pooled connection, and under load the pool saturates and the auth read times out, which
/// <see cref="Middleware.AuthenticationMiddleware"/> surfaces as an (unauthenticated) 401 for a
/// credential that is actually valid.
/// </summary>
/// <remarks>
/// Mirrors <see cref="PublicAccessCacheService"/>: <see cref="IMemoryCache"/>, keyed by
/// <c>(tenantId, hash)</c> so a hash never resolves across tenants, hits cached for
/// <see cref="HitTtl"/> and misses for the shorter <see cref="MissTtl"/> (a miss must not shadow a
/// grant created moments later, e.g. right after provisioning). Call <see cref="Evict"/> on grant
/// rotation/revocation; the TTL bounds worst-case staleness the same way the public-access cache
/// already does. The underlying read (<see cref="IOAuthGrantRepository.FindLiveDirectGrantAsync(System.Guid, DirectGrantLookup, System.DateTime, System.Threading.CancellationToken)"/>)
/// itself filters revoked/expired grants at the resolve instant, so a revoked key stops working
/// after evict-or-TTL. This is a singleton, so each cache miss resolves the (scoped) repository in a
/// fresh DI scope; the repository pins the tenant internally.
/// </remarks>
public sealed class ApiSecretGrantCacheService
{
    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ApiSecretGrantCacheService> _logger;

    private static readonly TimeSpan HitTtl = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MissTtl = TimeSpan.FromSeconds(15);

    public ApiSecretGrantCacheService(
        IMemoryCache cache,
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<ApiSecretGrantCacheService> logger)
    {
        _cache = cache;
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Resolves the live direct grant for a credential lookup on a tenant, from cache when possible.
    /// A lookup the cache cannot key (e.g. a digest-prefix import) resolves straight through.
    /// </summary>
    internal async Task<AuthenticatedDirectGrant?> ResolveAsync(Guid tenantId, DirectGrantLookup lookup)
    {
        var key = CacheKey(tenantId, lookup);
        if (key != null && _cache.TryGetValue(key, out AuthenticatedDirectGrant? cached))
        {
            return cached;
        }

        var found = await ResolveFromRepositoryAsync(tenantId, lookup);
        if (key != null)
        {
            _cache.Set(key, found, found != null ? HitTtl : MissTtl);
        }
        return found;
    }

    /// <summary>
    /// Drops the cached resolution for a credential on a tenant. Call after revoking or rotating a
    /// grant so the change is honoured before the TTL expires.
    /// </summary>
    public void Evict(Guid tenantId, string? tokenHash, string? legacySecretHash)
    {
        if (!string.IsNullOrEmpty(tokenHash))
        {
            _cache.Remove($"apisecret:{tenantId}:t:{tokenHash}");
        }
        if (!string.IsNullOrEmpty(legacySecretHash))
        {
            _cache.Remove($"apisecret:{tenantId}:l:{legacySecretHash}");
        }
    }

    private static string? CacheKey(Guid tenantId, DirectGrantLookup lookup) => lookup switch
    {
        // ApiKeyHandler passes a single hash; the join keeps the key stable and matches Evict,
        // which removes by that one stored hash.
        DirectGrantLookup.ByTokenHash t => $"apisecret:{tenantId}:t:{string.Join(',', t.Hashes)}",
        DirectGrantLookup.ByLegacySecretHash l => $"apisecret:{tenantId}:l:{l.Hash}",
        _ => null,
    };

    private async Task<AuthenticatedDirectGrant?> ResolveFromRepositoryAsync(
        Guid tenantId, DirectGrantLookup lookup)
    {
        // Singleton -> resolve the scoped repository in a fresh scope. FindLiveDirectGrantAsync
        // matches and pins the grant's own tenant, so no ambient tenant is needed.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var grants = scope.ServiceProvider.GetRequiredService<IOAuthGrantRepository>();
        var found = await grants.FindLiveDirectGrantAsync(
            tenantId, lookup, _timeProvider.GetUtcNow().UtcDateTime, CancellationToken.None);

        if (found == null)
        {
            _logger.LogDebug("No matching API key grant found (tenant {TenantId})", tenantId);
        }
        return found;
    }
}
