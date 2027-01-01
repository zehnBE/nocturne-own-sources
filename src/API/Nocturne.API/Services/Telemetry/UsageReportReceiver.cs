using Nocturne.API.Services.Platform;
using Nocturne.API.Services.Platform.Releases;

namespace Nocturne.API.Services.Telemetry;

/// <summary>
/// Where usage reports go, or null for a server that sends none.
/// </summary>
/// <remarks>
/// This build sends no usage reports: it carries no address to send them to, and no setting, switch or release
/// version gives it one. <see cref="UsageReportJob"/> then sends nothing; the page view counts stay on the server for the
/// days <see cref="PageViewCountFlusher"/> keeps them. A test registers a receiver of its own.
/// </remarks>
public sealed record UsageReportReceiver(Uri? Address)
{
    public static UsageReportReceiver For(
        IHostEnvironment environment, RunningRelease running, IDemoModeService demoMode) => new((Uri?)null);
}
