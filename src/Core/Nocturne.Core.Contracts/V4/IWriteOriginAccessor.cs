namespace Nocturne.Core.Contracts.V4;

/// <summary>
/// Infrastructure-friendly view of the ambient <see cref="WriteOrigin"/> for the current request.
/// </summary>
/// <remarks>
/// Repositories live below the API layer and therefore cannot depend on the API-layer
/// <c>IWriteOriginResolver</c>. This Core-level accessor exposes the same ambient classification so a
/// repository can skip <b>live-only</b> overhead — e.g. cross-source canonical deduplication — while a
/// bulk backfill/import is replaying single-source history. Resolves to <see cref="WriteOrigin.Live"/>
/// outside an HTTP request, so background/native paths keep their normal behaviour.
/// </remarks>
public interface IWriteOriginAccessor
{
    /// <summary>The write origin that applies to the current request (Live when none is set).</summary>
    WriteOrigin Current { get; }
}
