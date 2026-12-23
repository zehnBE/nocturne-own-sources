using Nocturne.Core.Contracts.V4;

namespace Nocturne.API.Services.V4;

/// <summary>
/// Resolves the <see cref="WriteOrigin"/> for the current HTTP request.
/// </summary>
/// <remarks>
/// A bulk-import client stamps every migration POST with the <c>X-Nocturne-Import</c> header. Those requests are
/// classified as <see cref="WriteOrigin.Backfill"/> so the repository chokepoint suppresses the
/// per-record real-time broadcast and the legacy-entry projection, both of which are pure
/// overhead when replaying multi-million-record history, and the dominant throughput cost.
/// Any request without the header stays <see cref="WriteOrigin.Live"/>, so normal uploads and
/// native writes keep broadcasting exactly as before.
/// </remarks>
/// <seealso cref="IWriteOriginResolver"/>
public sealed class WriteOriginResolver : IWriteOriginResolver, IWriteOriginAccessor
{
    /// <summary>Request header a bulk-import client sets to opt its writes into backfill mode.</summary>
    public const string ImportHeader = "X-Nocturne-Import";

    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of <see cref="WriteOriginResolver"/>.
    /// </summary>
    /// <param name="httpContextAccessor">Accessor for the ambient HTTP request.</param>
    public WriteOriginResolver(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public WriteOrigin Current
    {
        get
        {
            var headers = _httpContextAccessor.HttpContext?.Request?.Headers;
            if (headers is null)
                return WriteOrigin.Live;

            if (!headers.TryGetValue(ImportHeader, out var value))
                return WriteOrigin.Live;

            var raw = value.ToString();
            if (string.IsNullOrEmpty(raw))
                return WriteOrigin.Live;

            // Presence with any truthy value opts in; be lenient about the exact token.
            return raw is "1" or "true" or "yes" or "on"
                ? WriteOrigin.Backfill
                : WriteOrigin.Live;
        }
    }
}
