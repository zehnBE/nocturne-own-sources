using Nocturne.API.Services.Platform;
using Nocturne.API.Services.Platform.Releases;

namespace Nocturne.API.Services.Telemetry;

/// <summary>
/// Where usage reports go, or null for a server that sends none.
/// </summary>
/// <remarks>
/// The address is a constant that no setting changes. A server sends only when its operator has turned
/// reports on in the configuration (<c>UsageReports:Enabled</c>, off when unset), as a release build in
/// the Production environment with demo mode off, so development, tests and CI stacks, whose builds carry
/// no release version, send nothing. The switch on the platform admin page can then still turn them off.
/// A test registers a receiver of its own.
/// </remarks>
public sealed record UsageReportReceiver(Uri? Address)
{
    internal static readonly Uri Project = new("https://reports.nocturne.run/usage");

    /// <summary>The configuration key that turns usage reports on.</summary>
    public const string EnabledKey = "UsageReports:Enabled";

    public static UsageReportReceiver For(
        IHostEnvironment environment, RunningRelease running, IDemoModeService demoMode, bool enabled = true) =>
        new(enabled && environment.IsProduction() && running.IsRelease && !demoMode.IsEnabled ? Project : null);
}
