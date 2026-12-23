using Nocturne.Core.Contracts.V4;

namespace Nocturne.API.Services.V4;

/// <summary>
/// Resolves the <see cref="WriteOrigin"/> that applies to the current request, so live write paths
/// can classify a bulk import as <see cref="WriteOrigin.Backfill"/> instead of <see cref="WriteOrigin.Live"/>.
/// </summary>
/// <seealso cref="WriteOriginResolver"/>
public interface IWriteOriginResolver
{
    /// <summary>
    /// The write origin for the in-flight request: <see cref="WriteOrigin.Backfill"/> when the
    /// import header is present, otherwise <see cref="WriteOrigin.Live"/>.
    /// </summary>
    WriteOrigin Current { get; }
}
