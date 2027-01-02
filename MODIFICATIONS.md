# Modifications

This repository is the source code of a modified version of Nocturne
(<https://github.com/nightscout/nocturne>), licensed under the GNU Affero General Public License v3.0 like the original.

- Based on upstream commit `14713d60ece54418466ac37246e28f7935cfdb59`.
- Modified on 2027-01-02.

Files changed from that upstream commit (A added, M modified, D deleted):

- M `Dockerfile.web`
- M `src/API/Nocturne.API/Controllers/V1/DeviceStatusController.cs`
- M `src/API/Nocturne.API/Controllers/V4/Identity/TenantSettingsController.cs`
- A `src/API/Nocturne.API/Controllers/V4/Provisioning/ProvisioningController.cs`
- M `src/API/Nocturne.API/Extensions/ServiceRegistrationExtensions.cs`
- M `src/API/Nocturne.API/Hubs/TenantHubFilter.cs`
- M `src/API/Nocturne.API/Middleware/Handlers/ApiKeyHandler.cs`
- M `src/API/Nocturne.API/Middleware/Handlers/InstanceKeyHandler.cs`
- A `src/API/Nocturne.API/Multitenancy/TenantLogScope.cs`
- M `src/API/Nocturne.API/Multitenancy/TenantResolutionMiddleware.cs`
- M `src/API/Nocturne.API/Nocturne.API.csproj`
- A `src/API/Nocturne.API/Services/Auth/ApiSecretGrantCacheService.cs`
- M `src/API/Nocturne.API/Services/Auth/DirectGrantService.cs`
- M `src/API/Nocturne.API/Services/Auth/OidcAuthService.cs`
- M `src/API/Nocturne.API/Services/Auth/PlatformAdminBootstrapService.cs`
- M `src/API/Nocturne.API/Services/BackgroundServices/NightscoutConnectorBackgroundService.cs`
- M `src/API/Nocturne.API/Services/BackgroundServices/NocturneRemoteConnectorBackgroundService.cs`
- M `src/API/Nocturne.API/Services/CoachMarks/CoachMarkService.cs`
- M `src/API/Nocturne.API/Services/Database/DatabaseStartup.cs`
- M `src/API/Nocturne.API/Services/DeviceStatuses/DeviceStatusProjectionService.cs`
- M `src/API/Nocturne.API/Services/Entries/EntryService.cs`
- M `src/API/Nocturne.API/Services/Identity/TenantService.cs`
- M `src/API/Nocturne.API/Services/Jobs/JobScheduler.cs`
- M `src/API/Nocturne.API/Services/Platform/Releases/ReleaseCheckOptions.cs`
- M `src/API/Nocturne.API/Services/Telemetry/UsageReportReceiver.cs`
- M `src/API/Nocturne.API/Services/Treatments/IV4ToLegacyProjectionService.cs`
- M `src/API/Nocturne.API/Services/Treatments/TreatmentReadService.cs`
- M `src/API/Nocturne.API/Services/Treatments/V4ToLegacyProjectionService.cs`
- A `src/API/Nocturne.API/Services/V4/IWriteOriginResolver.cs`
- A `src/API/Nocturne.API/Services/V4/WriteOriginResolver.cs`
- M `src/Core/Nocturne.Core.Contracts/Multitenancy/ITenantService.cs`
- A `src/Core/Nocturne.Core.Contracts/V4/IWriteOriginAccessor.cs`
- M `src/Core/Nocturne.Core.Models/DeviceStatus.cs`
- M `src/Core/Nocturne.Core.Models/Entry.cs`
- A `src/Core/Nocturne.Core.Models/Serializers/EmptyArrayAsNullConverter.cs`
- M `src/Core/Nocturne.Core.Models/Treatment.cs`
- M `src/Infrastructure/Nocturne.Infrastructure.Data/EntityConfigurations/UserInterfaceConfigurations.cs`
- M `src/Infrastructure/Nocturne.Infrastructure.Data/Extensions/DatabaseInitializationExtensions.cs`
- M `src/Infrastructure/Nocturne.Infrastructure.Data/Repositories/FoodRepository.cs`
- M `src/Infrastructure/Nocturne.Infrastructure.Data/Repositories/StateSpanRepository.cs`
- M `src/Web/packages/app/src/env.ts`
- M `src/Web/packages/app/src/lib/hooks/resource-context.svelte.ts`
- M `src/Web/packages/app/src/lib/server/bot/index.ts`
- A `src/Web/packages/app/src/lib/source-code-url.ts`
- M `src/Web/packages/app/src/routes/(authenticated)/community/+page.svelte`
- M `src/Web/packages/app/src/routes/(authenticated)/settings/support/+page.svelte`
- M `src/Web/packages/app/src/routes/(legal)/privacy/+page.svelte`
- M `src/Web/packages/app/src/routes/(legal)/terms/+page.svelte`
- M `src/Web/packages/app/src/routes/(unauthenticated)/setup/SetupChrome.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/README.md`
- M `src/Web/vendor/water-ui/packages/water-ui/package.json`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/Artwork.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/AvatarWash.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/ConfirmationBackground.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/DropGroup.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/DropSurface.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/PaintedUnderline.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/ReportHeaderWash.svelte`
- M `src/Web/vendor/water-ui/packages/water-ui/src/components/SelectionEdge.svelte`
- A `src/Web/vendor/water-ui/packages/water-ui/src/engine.ts`
- M `src/Web/vendor/water-ui/packages/water-ui/src/index.ts`
- M `src/Web/vendor/water-ui/packages/water-ui/src/prewarm.ts`
- M `src/Web/vendor/water-ui/packages/water-ui/src/types.ts`
- M `tests/Unit/Nocturne.API.Tests/Middleware/Handlers/ApiKeyHandlerTests.cs`
- M `tests/Unit/Nocturne.API.Tests/Services/Entries/EntryServiceTests.cs`
- M `tests/Unit/Nocturne.API.Tests/Services/ServiceCacheTests.cs`

The CI workflows (`.github/workflows`) are removed: this version runs no CI.

The vendored library `src/Web/vendor/water-ui` carries no licence, so its 783 files are deleted; the package
`src/Web/vendor/water-ui/packages/water-ui` replaces it with own code under the AGPL-3.0.
