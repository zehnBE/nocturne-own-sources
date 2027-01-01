using System.Collections;
using Nocturne.Core.Contracts.Multitenancy;

namespace Nocturne.API.Multitenancy;

/// <summary>
/// The log scope that names the tenant a line belongs to (<c>TenantSlug</c>, <c>TenantId</c>). One API serves many
/// tenants, so each request (<see cref="TenantResolutionMiddleware"/>), scheduled job run, connector listener start and
/// hub call opens it for its tenant. A console formatter that writes scopes (JSON with <c>IncludeScopes</c>) then puts
/// the tenant on every line written inside it, which lets an operator hand each tenant its own lines. Without a tenant
/// it opens nothing: a line with no tenant is better than one with the wrong one. Inside an open scope for the same
/// tenant it opens nothing either, so a hub call inside its connection's request names the tenant once.
/// </summary>
public static class TenantLogScope
{
    public const string SlugKey = "TenantSlug";
    public const string IdKey = "TenantId";

    private static readonly AsyncLocal<Guid?> Open = new();

    /// <summary>Opens the scope on <paramref name="logger"/>; every logger shares it, since scopes flow with the call.</summary>
    public static IDisposable? Begin(ILogger logger, TenantContext? tenant)
    {
        if (tenant is null || Open.Value == tenant.TenantId)
            return null;

        var outer = Open.Value;
        var scope = logger.BeginScope(new State(tenant.Slug, tenant.TenantId));
        Open.Value = tenant.TenantId;
        return new Closing(scope, outer);
    }

    /// <summary>Opens the scope for the tenant the scope's <see cref="ITenantAccessor"/> holds, if any.</summary>
    public static IDisposable? Begin(IServiceProvider services) =>
        services.GetService<ITenantAccessor>()?.Context is { } tenant
            && services.GetService<ILoggerFactory>() is { } factory
                ? Begin(factory.CreateLogger(typeof(TenantLogScope)), tenant)
                : null;

    private sealed class Closing(IDisposable? scope, Guid? outer) : IDisposable
    {
        private bool _closed;

        public void Dispose()
        {
            if (_closed)
                return;

            _closed = true;
            Open.Value = outer;
            scope?.Dispose();
        }
    }

    private sealed class State(string slug, Guid id) : IReadOnlyList<KeyValuePair<string, object?>>
    {
        private readonly KeyValuePair<string, object?>[] _values =
            [new(SlugKey, slug), new(IdKey, id)];

        public KeyValuePair<string, object?> this[int index] => _values[index];

        public int Count => _values.Length;

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() =>
            ((IEnumerable<KeyValuePair<string, object?>>)_values).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => $"{SlugKey}:{slug}";
    }
}
