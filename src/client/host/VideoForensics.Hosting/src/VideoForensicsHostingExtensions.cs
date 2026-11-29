
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using VideoForensics.Client.Common.Contracts;
using VideoForensics.Client.Core;
using VideoForensics.Client.Core.Contracts;
using VideoForensics.Client.Core.Licensing;
using VideoForensics.Client.Core.Services;
using VideoForensics.Client.Core.Tools;
using VideoForensics.Client.Hosting.BackgroundServices;
using VideoForensics.Client.Hosting.Contracts;
using VideoForensics.Client.Hosting.Remote;
using VideoForensics.Client.Hosting.Services;
using VideoForensics.Core.Api.Contracts;
using VideoForensics.Core.Forensics.Implementations;
using VideoForensics.Core.Helpers.Platform;
using VideoForensics.Core.Providers.Common.Contracts;
using VideoForensics.Core.Telemetry.Configuration;
using VideoForensics.Core.Telemetry.DependencyInjection;
using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Core.Contracts;
using VideoForensics.Data.Core.DependencyInjection;
using VideoForensics.Data.Database.DbContext;
using VideoForensics.Data.Database.DependencyInjection;
using VideoForensics.Data.Database.Repositories;
using VideoForensics.Data.Database.Sqlite.DependencyInjection;
using VideoForensics.Data.Database.Sqlite.Migrations;
using VideoForensics.Providers.Ring;
using VideoForensics.Providers.Ring.Services;
using VideoForensics.Providers.Uniview;
using VideoForensics.Providers.Uniview.Services;
using VideoForensics.Providers.Wyze.Services;

namespace VideoForensics.Client.Hosting
{
    /// <summary>
    /// Shared DI registration for every VideoForensics host. Extracted from the console app's and
    /// MCP server's near-identical Program.cs registration blocks so there's one place that can
    /// drift instead of two - see the "MAUI Blazor Hybrid + Web App Conversion" plan, section 1.
    /// </summary>
    public static class VideoForensicsHostingExtensions
    {
        /// <summary>
        /// Fixed default password for the auto-seeded first SuperAdmin account (Username "admin"), used only
        /// when the Operators table is empty at startup. MustChangePassword is set true on this account, so
        /// it can never be used for anything beyond the very first login. Documented here AND in CLAUDE.md
        /// so an operator can find it without reading source: **ChangeMe123!**
        /// </summary>
        public const string DefaultSuperAdminPassword = "ChangeMe123!";

        /// <summary>
        /// Registers the Syncfusion Blazor license key if present. Delegates to <see cref="SyncfusionLicenseRegistrar"/>,
        /// the single home for license resolution; see its docs for the priority order.
        /// </summary>
        public static void RegisterSyncfusionLicenseIfPresent()
        {
            new SyncfusionLicenseRegistrar().RegisterIfPresent();
        }

        /// <summary>
        /// Builds a Ring authentication service for use by multiple registration paths (unkeyed,
        /// multi-provider auth factories, and keyed per-provider services). Centralizes the
        /// construction logic so there's exactly one place per service that builds it.
        /// </summary>
        private static IProviderAuthService BuildRingAuthService(IServiceProvider provider)
        {
            return new RingAuthService(
                provider.GetRequiredService<ILogger<RingAuthService>>(),
                provider.GetRequiredService<ISessionProvider>(),
                provider.GetRequiredService<ICredentialStore>(),
                provider.GetRequiredService<ICredentialRepository>(),
                provider.GetRequiredService<IRingAccountRepository>(),
                provider.GetRequiredService<IProviderAccountWriteRepository>(),
                provider.GetRequiredService<IUserWriteRepository>(),
                provider.GetRequiredService<VideoForensics.Core.Providers.Common.Contracts.INotificationDispatcher>(),
                endpoints: provider.GetService<VideoForensics.Providers.Ring.RingEndpointOptions>()
            );
        }

        /// <summary>
        /// Builds the Ring device-control service (light, siren, volume, night mode, motion detection, do-not-disturb).
        /// </summary>
        private static VideoForensics.Core.Providers.Common.Contracts.IDeviceControlService BuildRingDeviceControlService(IServiceProvider provider)
        {
            return new RingDeviceControlService(
                provider.GetRequiredService<ILogger<RingDeviceControlService>>(),
                provider.GetRequiredService<ISessionProvider>(),
                provider.GetRequiredService<VideoForensics.Data.Common.Contracts.IDeviceWriteRepository>(),
                provider.GetRequiredService<VideoForensics.Data.Common.Contracts.ILocationWriteRepository>(),
                provider.GetRequiredService<VideoForensics.Data.Common.Contracts.IDeviceLightEventRepository>());
        }

        /// <summary>
        /// Builds a Ring device discovery service for use by multiple registration paths.
        /// </summary>
        private static IDeviceDiscoveryService BuildRingDeviceDiscoveryService(IServiceProvider provider)
        {
            return new RingDeviceDiscoveryService(
                provider.GetRequiredService<ILogger<RingDeviceDiscoveryService>>(),
                provider.GetRequiredService<ISessionProvider>(),
                metadataRepository: provider.GetRequiredService<ILocationMetadataRepository>(),
                locationRepository: provider.GetRequiredService<ILocationWriteRepository>(),
                settingsPersister: provider.GetRequiredService<RingAccountSettingsPersister>(),
                eventHistoryWriter: provider.GetService<IRingEventHistoryWriter>(),
                syncState: provider.GetService<IRingAccountSyncState>(),
                providerAccountRepository: provider.GetService<VideoForensics.Data.Common.Contracts.IProviderAccountWriteRepository>(),
                userRepository: provider.GetService<VideoForensics.Data.Common.Contracts.IUserWriteRepository>()
            );
        }

        /// <summary>
        /// Builds the Ring account-settings persister (profile, ringtones, light groups, location mode) over the data-layer writer.
        /// </summary>
        private static RingAccountSettingsPersister BuildRingAccountSettingsPersister(IServiceProvider provider)
        {
            return new RingAccountSettingsPersister(
                provider.GetRequiredService<IRingAccountSettingsWriter>(),
                provider.GetRequiredService<ILogger<RingAccountSettingsPersister>>());
        }

        /// <summary>
        /// Registers <see cref="SnapshotSyncBackgroundService"/> and the Ring snapshot service it calls. On by default: SnapshotCapture:Enabled=false
        /// registers nothing. Server tier only (VideoForensics.Client.WebApp); never call this from a client host.
        /// </summary>
        public static IServiceCollection AddVideoForensicsSnapshotCapture(this IServiceCollection services, IConfiguration configuration)
        {
            if (!configuration.GetValue("SnapshotCapture:Enabled", defaultValue: true))
            {
                return services;
            }

            // Keyed by provider name, like the scheduled sync. Capture needs Ring's auth (to restore a session) and its snapshot service,
            // whether or not Ring is listed in ScheduledTasks:EnabledProviders.
            _ = services.AddKeyedScoped<IProviderAuthService>("Ring", (provider, key) => BuildRingAuthService(provider));
            _ = services.AddKeyedScoped<IProviderSnapshotCapture>("Ring", (provider, key) => BuildRingMediaDownloadService(provider));
            _ = services.AddKeyedSingleton<IProviderDeviceStatus, RingDeviceOnlineStatus>("Ring");
            services.TryAddSingleton(TimeProvider.System);
            // Singleton: the cycle holds the account pauses and device holds across ticks.
            _ = services.AddSingleton<SnapshotCycle>();
            _ = services.AddHostedService<SnapshotSyncBackgroundService>();

            // Daily trim of operational tables (error rows, call log, telemetry). Audit tables are not pruned.
            _ = services.AddHostedService<OperationalLogPruneService>();

            // Loops beat into ThreadHeartbeats; the watchdog logs any loop that stops ticking for five minutes.
            services.TryAddSingleton<ThreadHeartbeats>();
            // Transactions come from the data layer when the host registers it; without it there is nothing to report.
            _ = services.AddHostedService(sp => new ThreadWatchdogService(
                sp.GetRequiredService<ThreadHeartbeats>(),
                sp.GetRequiredService<ILogger<ThreadWatchdogService>>(),
                sp.GetRequiredService<TimeProvider>(),
                TimeSpan.FromMinutes(5),
                sp.GetService<VideoForensics.Data.Common.Diagnostics.InFlightTransactions>()));
            return services;
        }

        /// <summary>
        /// Builds a Ring media download service for use by multiple registration paths.
        /// </summary>
        private static VideoForensics.Providers.Ring.Services.RingMediaDownloadService BuildRingMediaDownloadService(IServiceProvider provider)
        {
            return new RingMediaDownloadService(
                provider.GetRequiredService<ILogger<RingMediaDownloadService>>(),
                provider.GetRequiredService<ISessionProvider>(),
                provider.GetRequiredService<IVideoForensicsDataClient>(),
                notificationDispatcher: provider.GetService<VideoForensics.Core.Providers.Common.Contracts.INotificationDispatcher>(),
                syncScheduleRepository: provider.GetService<VideoForensics.Data.Common.Contracts.ISyncScheduleWriteRepository>(),
                mediaPaths: provider.GetService<VideoForensics.Data.Common.Contracts.IMediaPathResolver>(),
                referenceCache: provider.GetService<VideoForensics.Data.Common.Contracts.IReferenceDataCache>()
            );
        }

        /// <summary>
        /// Builds a Ring event and config service for use by multiple registration paths.
        /// </summary>
        private static IEventAndConfigService BuildRingEventAndConfigService(IServiceProvider provider)
        {
            return new RingEventAndConfigService(
                provider.GetRequiredService<ILogger<RingEventAndConfigService>>(),
                provider.GetRequiredService<ISessionProvider>()
            );
        }

        /// <summary>
        /// Builds a Uniview authentication service for use by multiple registration paths.
        /// </summary>
        private static IProviderAuthService BuildUniviewAuthService(IServiceProvider provider)
        {
            return new UniviewAuthService(
                provider.GetRequiredService<ILogger<UniviewAuthService>>(),
                provider.GetRequiredService<IUniviewSessionProvider>(),
                provider.GetRequiredService<IForensicsConfiguration>(),
                provider.GetRequiredService<ICredentialRepository>(),
                provider.GetRequiredService<IFfmpegToolLocation>()
            );
        }

        /// <summary>
        /// Builds a Uniview device discovery service for use by multiple registration paths.
        /// </summary>
        private static IDeviceDiscoveryService BuildUniviewDeviceDiscoveryService(IServiceProvider provider)
        {
            return new UniviewDeviceDiscoveryService(
                provider.GetRequiredService<ILogger<UniviewDeviceDiscoveryService>>(),
                provider.GetRequiredService<IUniviewSessionProvider>(),
                provider.GetRequiredService<IForensicsConfiguration>()
            );
        }

        /// <summary>
        /// Builds a Uniview media download service for use by multiple registration paths.
        /// </summary>
        private static IMediaDownloadService BuildUniviewMediaDownloadService(IServiceProvider provider)
        {
            return new UniviewMediaDownloadService(
                provider.GetRequiredService<ILogger<UniviewMediaDownloadService>>(),
                provider.GetRequiredService<IUniviewSessionProvider>()
            );
        }

        /// <summary>
        /// Builds a Uniview event and config service for use by multiple registration paths.
        /// </summary>
        private static IEventAndConfigService BuildUniviewEventAndConfigService(IServiceProvider provider)
        {
            return new UniviewEventAndConfigService(
                provider.GetRequiredService<ILogger<UniviewEventAndConfigService>>(),
                provider.GetRequiredService<IUniviewSessionProvider>()
            );
        }

        /// <summary>
        /// Builds a Wyze authentication service for use by multiple registration paths.
        /// </summary>
        private static IProviderAuthService BuildWyzeAuthService(IServiceProvider provider)
        {
            return new WyzeAuthService(
                provider.GetRequiredService<ILogger<WyzeAuthService>>()
            );
        }

        /// <summary>
        /// Builds a Wyze device discovery service for use by multiple registration paths.
        /// </summary>
        private static IDeviceDiscoveryService BuildWyzeDeviceDiscoveryService(IServiceProvider provider)
        {
            return new WyzeDeviceDiscoveryService(
                provider.GetRequiredService<ILogger<WyzeDeviceDiscoveryService>>()
            );
        }

        /// <summary>
        /// Builds a Wyze media download service for use by multiple registration paths.
        /// </summary>
        private static IMediaDownloadService BuildWyzeMediaDownloadService(IServiceProvider provider)
        {
            return new WyzeMediaDownloadService(
                provider.GetRequiredService<ILogger<WyzeMediaDownloadService>>()
            );
        }

        /// <summary>
        /// Builds a Wyze event and config service for use by multiple registration paths.
        /// </summary>
        private static IEventAndConfigService BuildWyzeEventAndConfigService(IServiceProvider provider)
        {
            return new WyzeEventAndConfigService(
                provider.GetRequiredService<ILogger<WyzeEventAndConfigService>>()
            );
        }

        /// <summary>
        /// Builds a notification dispatcher for use by multiple registration paths.
        /// </summary>
        private static INotificationDispatcher BuildNotificationDispatcher(IServiceProvider provider)
        {
            return new NotificationDispatcher(
                provider.GetRequiredService<IEnumerable<INotificationProvider>>(),
                provider.GetRequiredService<ILogger<NotificationDispatcher>>(),
                provider.GetRequiredService<INoticeWriteRepository>(),
                provider.GetService<LocalNoticeFeed>()
            );
        }

        /// <summary>
        /// Registers the data access layer only (SQLite, EF Core repositories, Data.Core facade) -
        /// no provider/Ring services. Used by every host that needs a local database: the server-tier
        /// hosts (console, MCP) for their real DB, and eventually a MAUI client for its local
        /// offline-review cache.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="dbPath">Optional override for the SQLite database file path; defaults to the database root from StorageLocationProvider (see AddVideoForensicsSqlite).</param>
        public static IServiceCollection AddVideoForensicsDataLayer(this IServiceCollection services, string? dbPath = null)
        {
            _ = services.AddVideoForensicsSqlite(dbPath);
            _ = services.AddVideoForensicsDatabase();
            _ = services.AddVideoForensicsDataCore();

            // Reference data loaded on database generation (see ReferenceDataSeeder). Registered here so every data-layer host seeds the same rows.
            _ = services.AddSingleton<VideoForensics.Providers.Ring.Interfaces.IRingModelCatalog, VideoForensics.Providers.Ring.Catalog.RingModelCatalog>();
            _ = services.AddSingleton<IReferenceDataSource, RingReferenceDataSource>();

            // App-lock (plan §5.9) is device-local and only meaningful on MAUI - every host gets
            // this no-op default; VideoForensics.Client.MauiApp registers the real Preferences-backed
            // implementation afterward, which wins by DI's last-registration-wins rule.
            _ = services.AddSingleton<IAppLockPreferencesStore, NullAppLockPreferencesStore>();

            return services;
        }

        /// <summary>
        /// Registers the selected provider's four services (auth/discovery/download/event-config,
        /// per CLAUDE.md's "Adding a New Provider" convention) plus the download-orchestration and
        /// evidence-workflow services built on top of them. Today supports "Ring" (default) or "Uniview".
        /// Only ever called by a host that is allowed to talk to a provider directly (console, MCP, and
        /// later VideoForensics.Client.WebApp as "the server") - never by a thin client such as the planned MAUI app.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="activeProviderName">Name of the active provider ("Ring" or "Uniview"); defaults to "Ring" for backward compatibility.</param>
        /// <param name="telemetryOptions">Optional telemetry configuration; defaults to a disabled (no-op) <see cref="TelemetryOptions"/> instance when null, keeping telemetry opt-in and every existing caller unaffected.</param>
        public static IServiceCollection AddVideoForensicsServerCore(this IServiceCollection services, string activeProviderName = "Ring", TelemetryOptions? telemetryOptions = null)
        {
            // Server-side event reads and commands for Ui.Shared: DTO view over the write repository (see EventDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IOperatorRepository, VideoForensics.Core.Api.Contracts.Repositories.OperatorDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.INoticeRepository, VideoForensics.Core.Api.Contracts.Repositories.NoticeDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.INoticeDismissalRepository, VideoForensics.Core.Api.Contracts.Repositories.NoticeDismissalDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ISyncScheduleRepository, VideoForensics.Core.Api.Contracts.Repositories.SyncScheduleDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ISnapshotCaptureRepository, VideoForensics.Core.Api.Contracts.Repositories.SnapshotCaptureDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IDeviceHealthRepository, VideoForensics.Core.Api.Contracts.Repositories.DeviceHealthDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IEventDetailRepository, VideoForensics.Core.Api.Contracts.Repositories.EventDetailDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ICaseNoteRepository, VideoForensics.Core.Api.Contracts.Repositories.CaseNoteDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.INoteRepository, VideoForensics.Core.Api.Contracts.Repositories.NoteDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IEventRepository, VideoForensics.Core.Api.Contracts.Repositories.EventDtoRepository>();
            // Server-side flag reads and review commands for Ui.Shared: DTO view over the write repository (see MediaFlagDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IMediaFlagRepository, VideoForensics.Core.Api.Contracts.Repositories.MediaFlagDtoRepository>();
            // Server-side case reads and commands for Ui.Shared: DTO view over the write repository (see CaseDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ICaseRepository, VideoForensics.Core.Api.Contracts.Repositories.CaseDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ILegalHoldRepository, VideoForensics.Core.Api.Contracts.Repositories.LegalHoldDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IUserRepository, VideoForensics.Core.Api.Contracts.Repositories.UserDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IProviderAccountRepository, VideoForensics.Core.Api.Contracts.Repositories.ProviderAccountDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IJammingRepository, VideoForensics.Core.Api.Contracts.Repositories.JammingDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.ILocationRepository, VideoForensics.Core.Api.Contracts.Repositories.LocationDtoRepository>();
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IOperatorPreferencesRepository, VideoForensics.Core.Api.Contracts.Repositories.OperatorPreferencesDtoRepository>();
            // Server-side media reads for Ui.Shared: DTO view over the write repository (see MediaItemDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IMediaItemRepository, VideoForensics.Core.Api.Contracts.Repositories.MediaItemDtoRepository>();
            // Server-side device reads for Ui.Shared: DTO view over the write repository (see DeviceDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IDeviceRepository, VideoForensics.Core.Api.Contracts.Repositories.DeviceDtoRepository>();
            // Server-side typed settings reads for the device config route: DTO view over the data reader (see DeviceTypedSettingsDtoRepository).
            services.TryAddScoped<VideoForensics.Core.Api.Contracts.Repositories.IDeviceTypedSettingsReader, VideoForensics.Core.Api.Contracts.Repositories.DeviceTypedSettingsDtoRepository>();
            // MainLayout.razor (rendered by every host sharing Ui.Shared, WebApp included) @injects
            // IServerConnectivityState/IServerLocationInformationService - these were only ever
            // registered by AddVideoForensicsClientApi() for client hosts (MAUI), so a server-tier
            // host calling AddVideoForensicsServerCore() alone had nothing to satisfy that injection
            // and threw at render time. TryAddSingleton-based, so this is a safe default for the
            // server's own UI (which is never "unreachable" from its own perspective) and won't
            // conflict if a client host's own registrations also call this.
            _ = services.AddServerLocationServices();
            _ = services.AddSingleton<IStorageLocationProvider, StorageLocationProvider>();

            // Provider-agnostic telemetry abstraction (ITelemetryProvider). Opt-in: a null/disabled
            // TelemetryOptions registers the no-op NullTelemetryProvider and wires up nothing else,
            // so existing callers that don't pass telemetryOptions see no behavior change.
            _ = services.AddVideoForensicsTelemetry(telemetryOptions ?? new TelemetryOptions());

            // Shared session providers (must be singleton so all services/scopes observe the same
            // keyed session map - see ISessionProvider's per-account redesign). ICredentialStore is
            // a plain file-based store with no Scoped dependency of its own, safe to stay Singleton.
            // Both Ring and Uniview session providers are registered unconditionally - no harm even
            // if the active provider doesn't use one, and future multi-provider support may need both.
            _ = services.AddSingleton<ISessionProvider, SessionProvider>();
            _ = services.AddSingleton<IUniviewSessionProvider, UniviewSessionProvider>();
            _ = services.AddSingleton<ICredentialStore>(new CredentialStore());
            // Scoped, not Singleton: CloudflareTokenStore reads IAppSettingRepository, which is Scoped.
            // A Singleton here is the same captive-dependency bug as the services above.
            _ = services.AddScoped<ICloudflareTokenStore, CloudflareTokenStore>();
            _ = services.AddHttpClient<ICloudflareApiClient, CloudflareApiClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.cloudflare.com/");
                client.Timeout = TimeSpan.FromSeconds(30);
            });

            // Sync console lines: written by the sync runner and first-sync coordinator, drained by the progress broadcaster.
            _ = services.AddSingleton<VideoForensics.Client.Common.Contracts.ISyncActivityLog, VideoForensics.Client.Hosting.Services.SyncActivityLog>();
            // Latest per-file sync progress: written by each pull (scoped download service), read by the progress broadcaster.
            _ = services.AddSingleton<VideoForensics.Client.Hosting.Contracts.ISyncProgressStore, VideoForensics.Client.Hosting.Services.SyncProgressStore>();

            // Provider services, with factories providing typed loggers. Scoped, not Singleton
            // (a change from the original console/MCP Program.cs, caught by a DI-graph smoke test
            // during M1): each auth service depends on Scoped repositories - a Singleton capturing
            // them is the same captive-dependency problem as the services below. Scoped-depending-on-
            // Singleton (ISessionProvider, ICredentialStore, IUniviewSessionProvider) is fine; only
            // the reverse is the bug. For today's single-root-scope console/MCP hosts this is observably
            // identical to Singleton.
            if (string.Equals(activeProviderName, "Ring", StringComparison.OrdinalIgnoreCase))
            {
                _ = services.AddScoped<IProviderAuthService>(BuildRingAuthService);
                _ = services.AddScoped<IDeviceDiscoveryService>(BuildRingDeviceDiscoveryService);
                services.TryAddScoped<RingAccountSettingsPersister>(BuildRingAccountSettingsPersister);
                _ = services.AddScoped<IMediaDownloadService>(BuildRingMediaDownloadService);
                _ = services.AddScoped<IEventAndConfigService>(BuildRingEventAndConfigService);
                _ = services.AddScoped<VideoForensics.Core.Providers.Common.Contracts.IDeviceControlService>(BuildRingDeviceControlService);
                _ = services.AddScoped<IVideoProvider>(provider =>
                    new RingVideoProvider(
                        provider.GetRequiredService<ILogger<RingVideoProvider>>(),
                        provider.GetRequiredService<IProviderAuthService>(),
                        provider.GetRequiredService<IDeviceDiscoveryService>(),
                        provider.GetRequiredService<IMediaDownloadService>(),
                        provider.GetRequiredService<IEventAndConfigService>()
                    )
                );

                // Ring self-test orchestrator and service: run state must survive across scoped requests,
                // so registered as Singleton (same reasoning as ISessionProvider). Registered against
                // its interface, not the concrete type, since LocalRingSelfTestService depends on
                // IRingSelfTestOrchestrator.
                _ = services.AddSingleton<IRingSelfTestOrchestrator, RingSelfTestOrchestrator>();
                _ = services.AddScoped<IRingSelfTestService, LocalRingSelfTestService>();
            }
            else if (string.Equals(activeProviderName, "Uniview", StringComparison.OrdinalIgnoreCase))
            {
                _ = services.AddScoped<IProviderAuthService>(BuildUniviewAuthService);
                _ = services.AddScoped<IDeviceDiscoveryService>(BuildUniviewDeviceDiscoveryService);
                _ = services.AddScoped<IMediaDownloadService>(BuildUniviewMediaDownloadService);
                _ = services.AddScoped<IEventAndConfigService>(BuildUniviewEventAndConfigService);
                _ = services.AddScoped<IVideoProvider>(provider =>
                    new UniviewVideoProvider(
                        provider.GetRequiredService<ILogger>(),
                        provider.GetRequiredService<IProviderAuthService>(),
                        provider.GetRequiredService<IDeviceDiscoveryService>(),
                        provider.GetRequiredService<IMediaDownloadService>(),
                        provider.GetRequiredService<IEventAndConfigService>()
                    )
                );
            }
            else
            {
                throw new InvalidOperationException($"Unknown ActiveProvider '{activeProviderName}' - expected 'Ring' or 'Uniview'.");
            }

            // Independent of the single "active" provider above: lets "Add Account" authenticate against
            // any registered provider by name, not just whichever one this server booted with.
            var multiProviderAuthFactories = new Dictionary<string, Func<IServiceProvider, IProviderAuthService>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Ring"] = BuildRingAuthService,
                ["Uniview"] = BuildUniviewAuthService,
                ["Wyze"] = BuildWyzeAuthService,
            };
            _ = services.AddScoped<IMultiProviderAuthService>(provider => new MultiProviderAuthService(provider, multiProviderAuthFactories));

            // Runtime configuration. Starts out holding class defaults; the caller loads persisted
            // settings into this same singleton via InitializeVideoForensicsDataAsync below, once the
            // DB is ready - every service already holding a reference observes the loaded values too.
            _ = services.AddSingleton<IForensicsConfiguration>(new ForensicsConfiguration());

            // Scoped, not Singleton, for these three: caught by a DI-graph smoke test during M1 -
            // every one of them transitively depends on a Scoped repository (IAppSettingRepository,
            // IMediaItemWriteRepository, IEventWriteRepository, IDeviceWriteRepository, IActionLogRepository,
            // IVideoForensicsDataClient are all registered TryAddScoped/AddScoped by the data layer).
            // A Singleton capturing a Scoped dependency is a captive-dependency bug: harmless today
            // because console/MCP never create child scopes and never run ValidateScopes, but it
            // would silently break (or, once ValidateOnBuild is on, fail outright) the moment a real
            // per-circuit-scoped host (Blazor Server, per the MAUI/Web plan) exists. Matching
            // JammingToolsOrchestrator's already-Scoped registration below for the same reason.
            _ = services.AddScoped<IEvidenceValidationService>(serviceProvider =>
            {
                ILogger<EvidenceValidationOrchestrator> logger = serviceProvider.GetRequiredService<ILogger<EvidenceValidationOrchestrator>>();
                IEventAndConfigService eventAndConfigService = serviceProvider.GetRequiredService<IEventAndConfigService>();
                IEventWriteRepository eventRepository = serviceProvider.GetRequiredService<IEventWriteRepository>();
                IDeviceWriteRepository deviceRepository = serviceProvider.GetRequiredService<IDeviceWriteRepository>();
                IIntegrityVerificationService integrityService = serviceProvider.GetRequiredService<IIntegrityVerificationService>();
                IMediaItemWriteRepository mediaItemRepository = serviceProvider.GetRequiredService<IMediaItemWriteRepository>();
                VideoForensics.Data.Core.Contracts.IMediaThumbnailService thumbnails = serviceProvider.GetRequiredService<VideoForensics.Data.Core.Contracts.IMediaThumbnailService>();
                IProviderReconciliationService reconciliationService = serviceProvider.GetRequiredService<IProviderReconciliationService>();
                return new EvidenceValidationOrchestrator(logger, eventAndConfigService, eventRepository, deviceRepository, integrityService, mediaItemRepository, thumbnails, reconciliationService);
            });
            _ = services.AddSingleton<IEvidenceValidationJobs, EvidenceValidationJobService>();

            _ = services.AddScoped<IEvidenceExportService>(serviceProvider =>
            {
                ILogger<EvidenceExportOrchestrator> logger = serviceProvider.GetRequiredService<ILogger<EvidenceExportOrchestrator>>();
                IMediaItemWriteRepository mediaItemRepository = serviceProvider.GetRequiredService<IMediaItemWriteRepository>();
                IIntegrityVerificationService integrityVerificationService = serviceProvider.GetRequiredService<IIntegrityVerificationService>();
                IActionLogRepository actionLogRepository = serviceProvider.GetRequiredService<IActionLogRepository>();
                IExportRecordService exportRecordService = serviceProvider.GetRequiredService<IExportRecordService>();
                ICaseWriteRepository caseRepository = serviceProvider.GetRequiredService<ICaseWriteRepository>();
                IReportGenerationService reportService = serviceProvider.GetRequiredService<IReportGenerationService>();
                IForensicsConfigurationService configurationService = serviceProvider.GetRequiredService<IForensicsConfigurationService>();
                IStorageLocationProvider storageLocationProvider = serviceProvider.GetRequiredService<IStorageLocationProvider>();
                VideoForensics.Data.Common.Contracts.ISnapshotCaptureWriteRepository snapshotCaptures = serviceProvider.GetRequiredService<VideoForensics.Data.Common.Contracts.ISnapshotCaptureWriteRepository>();
                return new EvidenceExportOrchestrator(logger, mediaItemRepository, integrityVerificationService, actionLogRepository, exportRecordService, caseRepository, reportService, configurationService, storageLocationProvider, snapshotCaptures: snapshotCaptures);
            });

            // Backup export/import (event reimport feature): embeds/reads a DB record GUID in a
            // media file's own container metadata (independent of the JSON sidecar), and exports/
            // imports the whole database as portable JSON+zip, so evidence can be reconstituted into
            // a fresh database on another machine.
            _ = services.AddScoped<IMediaMetadataTagger>(serviceProvider =>
                new FfmpegMediaMetadataTagger(
                    serviceProvider.GetRequiredService<ILogger<FfmpegMediaMetadataTagger>>(),
                    binDirectory: serviceProvider.GetRequiredService<IFfmpegToolLocation>().BinDirectory)
            );

            _ = services.AddScoped<IBackupExportService>(serviceProvider =>
            {
                ILogger<BackupExportOrchestrator> logger = serviceProvider.GetRequiredService<ILogger<BackupExportOrchestrator>>();
                IProviderAccountWriteRepository providerAccountRepository = serviceProvider.GetRequiredService<IProviderAccountWriteRepository>();
                ILocationWriteRepository locationRepository = serviceProvider.GetRequiredService<ILocationWriteRepository>();
                IDeviceWriteRepository deviceRepository = serviceProvider.GetRequiredService<IDeviceWriteRepository>();
                IEventWriteRepository eventRepository = serviceProvider.GetRequiredService<IEventWriteRepository>();
                IDownloadEventRepository downloadEventRepository = serviceProvider.GetRequiredService<IDownloadEventRepository>();
                IMediaItemWriteRepository backupMediaItemRepository = serviceProvider.GetRequiredService<IMediaItemWriteRepository>();
                IForensicsConfiguration forensicsConfiguration = serviceProvider.GetRequiredService<IForensicsConfiguration>();
                IMediaMetadataTagger metadataTagger = serviceProvider.GetRequiredService<IMediaMetadataTagger>();
                return new BackupExportOrchestrator(logger, providerAccountRepository, locationRepository, deviceRepository, eventRepository, downloadEventRepository, backupMediaItemRepository, forensicsConfiguration, metadataTagger);
            });

            _ = services.AddScoped<IBackupImportService>(serviceProvider =>
                new BackupImportOrchestrator(
                    serviceProvider.GetRequiredService<ILogger<BackupImportOrchestrator>>(),
                    serviceProvider.GetRequiredService<IUnitOfWork>(),
                    serviceProvider.GetRequiredService<IDeviceWriteRepository>(),
                    serviceProvider.GetRequiredService<IDingIdLinkRepository>()
                )
            );

            _ = services.AddSingleton<ConfigurationCache>();
            _ = services.AddScoped<IForensicsConfigurationService>(serviceProvider =>
                new ForensicsConfigurationService(
                    serviceProvider.GetRequiredService<ILogger<ForensicsConfigurationService>>(),
                    serviceProvider.GetRequiredService<IAppSettingRepository>(),
                    serviceProvider.GetRequiredService<IFfmpegToolLocation>(),
                    changeNotifier: serviceProvider.GetService<IConfigurationChangeNotifier>(),
                    cache: serviceProvider.GetRequiredService<ConfigurationCache>()
                )
            );

            // Server-tier release channel: reads/persists IForensicsConfiguration directly (client hosts get RemoteReleaseChannelService).
            _ = services.AddScoped<IReleaseChannelService, VideoForensics.Client.Hosting.Local.LocalReleaseChannelService>();

            // Constructor-injected (all dependencies already registered above)
            _ = services.AddScoped<JammingToolsOrchestrator>();
            _ = services.AddScoped<VideoForensics.Client.Common.Contracts.IJammingToolsOrchestrator>(sp => sp.GetRequiredService<JammingToolsOrchestrator>());
            _ = services.AddScoped<ConfigToolsOrchestrator>();
            _ = services.AddScoped<VideoForensics.Client.Common.Contracts.IConfigToolsOrchestrator>(sp => sp.GetRequiredService<ConfigToolsOrchestrator>());

            // RSSI/device-health background sync (plan §3). IProviderHealthSource is a per-provider
            // optional capability - Ring's is registered here the same way its other four services
            // are; a future provider without health telemetry simply registers nothing and
            // DeviceHealthSyncService skips it. IBatteryStatusProvider defaults to "always on AC" for
            // every server-tier host (console, MCP, WebApp) - only a MAUI client would ever override
            // this, and MAUI never runs this background service in the first place (see its own doc
            // comment). AddHostedService is safe to call from every server-tier host's own
            // AddVideoForensicsServerCore() call site; ASP.NET Core and the generic Host both already
            // de-duplicate re-registrations of the same singleton BackgroundService type.
            _ = services.AddScoped<IProviderHealthSource, RingHealthSource>();
            _ = services.AddSingleton<IBatteryStatusProvider, AlwaysOnAcPower>();
            _ = services.AddScoped<SignalDeviationAlerts>();
            _ = services.AddScoped<BitrateDeviationAlerts>();
            _ = services.AddHostedService<DeviceHealthSyncService>();
            services.TryAddSingleton(TimeProvider.System);
            _ = services.AddHostedService<ScheduledReportService>();
            _ = services.AddHostedService<MediaThumbnailBackfillService>();
            _ = services.AddHostedService<MediaPreviewBackfillService>();
            _ = services.AddHostedService<JammingAnalysisBackfillService>();
            _ = services.AddHostedService<MediaCodecBackfillService>();
            _ = services.AddHostedService<MediaFlagBackfillService>();
            _ = services.AddHostedService<PlaceholderSnapshotBackfillService>();
            _ = services.AddScoped<MediaFlagDeviationBackfill>();
            _ = services.AddHostedService<MediaFlagDeviationBackfillService>();

            // Live view (Phase 6 - DI wiring). Register provider implementations (Ring, Wyze, Uniview),
            // orchestrator, and background services for idle timeouts and bitrate calibration.
            // Multiple registrations of the same interface (ILiveViewCapableProvider) with different
            // implementations is fine - IEnumerable<ILiveViewCapableProvider> resolves all three.
            _ = services.AddScoped<ILiveViewCapableProvider, RingLiveViewProvider>();
            _ = services.AddScoped<ILiveViewCapableProvider, WyzeLiveViewProvider>();
            _ = services.AddScoped<ILiveViewCapableProvider, UniviewLiveViewProvider>();
            _ = services.AddSingleton<ILiveViewSessionService, LiveViewSessionOrchestrator>();
            // No-op publisher by default; batch 3b registers the SignalR-backed publisher ahead of this (TryAdd keeps it overridable).
            services.TryAddSingleton<ILiveViewTelemetryPublisher, NullLiveViewTelemetryPublisher>();
            _ = services.AddSingleton<ElevatedPollingWindowTracker>();
            _ = services.AddSingleton<VideoForensics.Core.Forensics.Interfaces.ILiveViewInterferenceScorer, LiveViewInterferenceScorer>();
            _ = services.AddHostedService<LiveViewIdleTimeoutService>();
            _ = services.AddHostedService<CameraBitrateCalibrationService>();

            // Update-check background service (plan §3). Periodically polls GitHub for a newer release
            // and either notifies or auto-downloads/launches the installer based on configuration.
            _ = services.AddHttpClient<IGitHubReleaseClient, GitHubReleaseClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.github.com/");
                client.DefaultRequestHeaders.UserAgent.ParseAdd("VideoForensics-UpdateCheck/1.0");
            });
            _ = services.AddSingleton<Client.Common.Contracts.IUpdateCheckService, VideoForensics.Client.Hosting.BackgroundServices.UpdateCheckService>();
            _ = services.AddHostedService(sp => (VideoForensics.Client.Hosting.BackgroundServices.UpdateCheckService)sp.GetRequiredService<Client.Common.Contracts.IUpdateCheckService>());

            // Media storage seam (plan §4/M5) - only LocalDiskMediaStorageProvider behind it today.
            _ = services.AddScoped<IMediaStorageProvider, LocalDiskMediaStorageProvider>();
            _ = services.AddScoped<IMediaPathResolver, VideoForensics.Data.Core.Services.MediaPathResolver>();

            // Evidence "grab still with hash" (plan §8a): server-side ffmpeg frame extraction plus
            // the orchestrator that persists the derived still, its chain-of-custody entry, and an
            // optional case pin.
            _ = services.AddScoped<VideoForensics.Core.Providers.Core.IMediaFrameExtractor>(serviceProvider =>
                new VideoForensics.Core.Providers.Core.FfmpegMediaFrameExtractor(
                    serviceProvider.GetRequiredService<ILogger<VideoForensics.Core.Providers.Core.FfmpegMediaFrameExtractor>>(),
                    ffmpegPath: VideoForensics.Core.Providers.Core.FfmpegPathResolver.Resolve(
                        null, "ffmpeg", serviceProvider.GetRequiredService<IFfmpegToolLocation>().BinDirectory)));

            _ = services.AddScoped<IMediaStillCaptureService>(serviceProvider =>
                new MediaStillCaptureOrchestrator(
                    serviceProvider.GetRequiredService<ILogger<MediaStillCaptureOrchestrator>>(),
                    serviceProvider.GetRequiredService<IMediaItemWriteRepository>(),
                    serviceProvider.GetRequiredService<IMediaStillRepository>(),
                    serviceProvider.GetRequiredService<IMediaStorageProvider>(),
                    serviceProvider.GetRequiredService<VideoForensics.Core.Providers.Core.IMediaFrameExtractor>(),
                    serviceProvider.GetRequiredService<IActionLogRepository>(),
                    serviceProvider.GetRequiredService<ICaseWriteRepository>(),
                    serviceProvider.GetRequiredService<IMediaPathResolver>()));

            // Live-view "grab still": stores a frame grabbed from a live camera as a Still media item.
            _ = services.AddScoped<VideoForensics.Client.Core.Services.ILiveStillStore>(serviceProvider =>
                new VideoForensics.Client.Core.Services.LiveStillStore(
                    serviceProvider.GetRequiredService<ILogger<VideoForensics.Client.Core.Services.LiveStillStore>>(),
                    serviceProvider.GetRequiredService<IMediaItemWriteRepository>(),
                    serviceProvider.GetRequiredService<IMediaStorageProvider>(),
                    serviceProvider.GetRequiredService<IMediaPathResolver>(),
                    serviceProvider.GetRequiredService<IActionLogRepository>()));

            // Live-view grab still: the server-side capture (resolves the camera, then stores through ILiveStillStore).
            _ = services.AddScoped<VideoForensics.Client.Common.Contracts.ILiveStillCaptureService, VideoForensics.Client.Core.Services.LiveStillCaptureService>();

            // IMemoryCache backs the short-lived auth caches registered below (WebAuthn ceremonies, 2FA pending
            // logins, login attempts). Registered here so every server-tier host gets it, not only WebApp.
            _ = services.AddMemoryCache();

            // Pairing/RBAC/security-audit backbone (plan §5, M6). IPairingTokenService is
            // per-process in-memory state (short-lived tokens), so it must be Singleton.
            // ISessionTokenService only needs the already-registered IDataProtectionProvider.
            // IDeviceCodePairingService is also per-process in-memory state (10-min sessions).
            _ = services.AddSingleton<IPairingTokenService, PairingTokenService>();
            _ = services.AddSingleton<IDeviceCodePairingService, DeviceCodePairingService>();
            _ = services.AddSingleton<IWebAuthnCeremonyCache, WebAuthnCeremonyCache>();
            _ = services.AddSingleton<ITwoFactorPendingAuthCache, TwoFactorPendingAuthCache>();
            _ = services.AddSingleton<ISessionTokenService, SessionTokenService>();
            _ = services.AddSingleton<ISessionTierHeaderProtector, SessionTierHeaderProtector>();
            _ = services.AddSingleton<IStepUpAuthService, StepUpAuthService>();
            _ = services.AddSingleton<IMediaAccessTicketService, MediaAccessTicketService>();
            _ = services.AddSingleton<INetworkTierResolver, NetworkTierResolver>();
            _ = services.AddScoped<ISecurityAuditLogger, SecurityAuditLogger>();
            _ = services.AddScoped<IProviderApiBudgetGuard, ProviderApiBudgetGuard>();

            // Urgent notifications (plan §5.6) - fanned out from SecurityAuditLogger itself, not
            // from individual call sites, so a new urgent event type never needs a second wire-up.
            // Email is the one channel built so far (the plan's stated reliable baseline); Web Push
            // is now also implemented - MAUI toast remains deliberately not yet implemented (see
            // INotificationProvider's doc comment for why the extensibility point exists regardless).
            _ = services.AddScoped<ISmtpPasswordStore, SmtpPasswordStore>();
            _ = services.AddScoped<ISmtpMailSender, MailKitSmtpMailSender>();
            _ = services.AddScoped<IAuthMethodSettingsService, AuthMethodSettingsService>();
            _ = services.AddScoped<IUrgencyOverrideStore, UrgencyOverrideStore>();
            _ = services.AddScoped<INotificationProvider, EmailNotificationProvider>();
            _ = services.AddScoped<EmailNotificationProvider>();
            _ = services.AddScoped<INotificationDispatcher>(BuildNotificationDispatcher);

            // Event pull service for background sync of provider account events (Phase 2).
            _ = services.AddScoped<IEventPullService, EventPullService>();
            // The only provider inventory and device-configuration path: the scheduler and manual sync call it, pulls never do.
            _ = services.AddScoped<IInventorySyncService, InventorySyncService>();
            _ = services.AddScoped<ISnapshotSyncService, SnapshotSyncService>();
            _ = services.AddScoped<ISnapshotRollupService, SnapshotRollupService>();
            _ = services.AddScoped<IAccountSyncRunner, AccountSyncRunner>();

            return services;
        }

        /// <summary>
        /// Registers keyed provider services for each enabled provider, allowing background/scheduled-task
        /// code to resolve services by provider name via [FromKeyedServices(providerName)] or
        /// IServiceProvider.GetRequiredKeyedService{T}(providerName). This is a sibling to
        /// AddVideoForensicsServerCore (which stays as-is for MAUI/UI interactive workflows); the
        /// unkeyed single-active-provider registration remains the canonical per-scope default.
        /// </summary>
        /// <param name="services">The service collection to register into.</param>
        /// <param name="enabledProviders">List of provider names to register (e.g., ["Ring", "Wyze"]); case-insensitive matching.</param>
        public static IServiceCollection AddVideoForensicsMultiProviderServices(
            this IServiceCollection services, IEnumerable<string> enabledProviders)
        {
            foreach (string providerName in enabledProviders ?? Enumerable.Empty<string>())
            {
                // Wyze sign-in, device discovery and media download are not implemented yet; fail at startup, not on the first sync.
                if (string.Equals(providerName, "Wyze", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Wyze is not available yet: sign-in, device discovery and media download are not implemented. Remove it from ScheduledTasks:EnabledProviders.");
                }

                if (string.Equals(providerName, "Ring", StringComparison.OrdinalIgnoreCase))
                {
                    _ = services.AddKeyedScoped<IProviderAuthService>(providerName, (provider, key) => BuildRingAuthService(provider));
                    _ = services.AddKeyedScoped<IDeviceDiscoveryService>(providerName, (provider, key) => BuildRingDeviceDiscoveryService(provider));
                    services.TryAddScoped<RingAccountSettingsPersister>(BuildRingAccountSettingsPersister);
                    _ = services.AddKeyedScoped<IMediaDownloadService>(providerName, (provider, key) => BuildRingMediaDownloadService(provider));
                    _ = services.AddKeyedScoped<IEventAndConfigService>(providerName, (provider, key) => BuildRingEventAndConfigService(provider));
                    _ = services.AddKeyedScoped<IProviderHealthSource, RingHealthSource>(
                        providerName,
                        (provider, key) =>
                        {
                            ILogger<RingHealthSource> logger = provider.GetRequiredService<ILogger<RingHealthSource>>();
                            ISessionProvider sessionProvider = provider.GetRequiredService<ISessionProvider>();
                            IProviderAccountWriteRepository accountRepository = provider.GetRequiredService<VideoForensics.Data.Common.Contracts.IProviderAccountWriteRepository>();
                            // Must be resolved keyed by "Ring", not the unkeyed IProviderAuthService - this loop
                            // registers Ring/Uniview/Wyze side by side, and the unkeyed overload only ever
                            // returns whichever provider's factory happened to run last in the loop above.
                            IProviderAuthService authService = provider.GetRequiredKeyedService<VideoForensics.Core.Providers.Common.Contracts.IProviderAuthService>(providerName);
                            return new RingHealthSource(logger, sessionProvider, accountRepository, authService);
                        });
                }
                else if (string.Equals(providerName, "Uniview", StringComparison.OrdinalIgnoreCase))
                {
                    _ = services.AddKeyedScoped<IProviderAuthService>(providerName, (provider, key) => BuildUniviewAuthService(provider));
                    _ = services.AddKeyedScoped<IDeviceDiscoveryService>(providerName, (provider, key) => BuildUniviewDeviceDiscoveryService(provider));
                    _ = services.AddKeyedScoped<IMediaDownloadService>(providerName, (provider, key) => BuildUniviewMediaDownloadService(provider));
                    _ = services.AddKeyedScoped<IEventAndConfigService>(providerName, (provider, key) => BuildUniviewEventAndConfigService(provider));
                }
                else if (string.Equals(providerName, "Wyze", StringComparison.OrdinalIgnoreCase))
                {
                    _ = services.AddKeyedScoped<IProviderAuthService>(providerName, (provider, key) => BuildWyzeAuthService(provider));
                    _ = services.AddKeyedScoped<IDeviceDiscoveryService>(providerName, (provider, key) => BuildWyzeDeviceDiscoveryService(provider));
                    _ = services.AddKeyedScoped<IMediaDownloadService>(providerName, (provider, key) => BuildWyzeMediaDownloadService(provider));
                    _ = services.AddKeyedScoped<IEventAndConfigService>(providerName, (provider, key) => BuildWyzeEventAndConfigService(provider));
                }
                else
                {
                    throw new InvalidOperationException($"Unknown provider '{providerName}' in AddVideoForensicsMultiProviderServices - expected 'Ring', 'Uniview', or 'Wyze'.");
                }

                // The pull is built from this provider's own keyed event and discovery services, so a manual sync of one
                // provider's account never pulls through whichever provider registered last.
                _ = services.AddKeyedScoped<IEventPullService>(providerName, (provider, key) => new EventPullService(
                    provider.GetRequiredKeyedService<IEventAndConfigService>(providerName),
                    provider.GetRequiredService<IDeviceWriteRepository>(),
                    provider.GetRequiredService<ILocationWriteRepository>(),
                    provider.GetRequiredService<IProviderAccountWriteRepository>(),
                    provider.GetService<ILogger<EventPullService>>(),
                    provider.GetKeyedService<IMediaDownloadService>(providerName),
                    storage: provider.GetService<IStorageLocationProvider>(),
                    configurationService: provider.GetService<IForensicsConfigurationService>(),
                    progress: provider.GetService<VideoForensics.Client.Hosting.Contracts.ISyncProgressStore>(),
                    mediaPaths: provider.GetService<IMediaPathResolver>(),
                    referenceCache: provider.GetRequiredService<IReferenceDataCache>(),
                    budgetGuard: provider.GetService<IProviderApiBudgetGuard>(),
                    events: provider.GetService<IEventWriteRepository>()));
                _ = services.AddKeyedScoped<IInventorySyncService>(providerName, (provider, key) => new InventorySyncService(
                    provider.GetRequiredKeyedService<IDeviceDiscoveryService>(providerName),
                    provider.GetRequiredKeyedService<IEventAndConfigService>(providerName),
                    provider.GetRequiredService<ILocationWriteRepository>(),
                    provider.GetRequiredService<IDeviceWriteRepository>(),
                    provider.GetRequiredService<IReferenceDataCache>(),
                    provider.GetRequiredService<ILogger<InventorySyncService>>(),
                    provider.GetRequiredService<IDeviceConfigRepository>()));
            }

            return services;
        }

        /// <summary>
        /// Registers server location and connectivity state services (Task 1 & 2) that display
        /// server connection information in the UI and detect offline states. Defaults to no-op
        /// implementations suitable for the server itself; client hosts (MAUI) override these
        /// with their own implementations that use local discovery and connectivity tracking.
        /// </summary>
        public static IServiceCollection AddServerLocationServices(this IServiceCollection services)
        {
            // Register default implementations for hosts where server location info is not tracked
            // (e.g., WebApp where the current process IS the server). MAUI and other clients
            // override these with their own implementations after this call.
            services.TryAddSingleton<VideoForensics.Client.Ui.Shared.Services.IServerLocationInformationService, VideoForensics.Client.Ui.Shared.Services.DefaultServerLocationInformationService>();
            services.TryAddSingleton<VideoForensics.Client.Ui.Shared.Services.IServerConnectivityState, VideoForensics.Client.Ui.Shared.Services.DefaultServerConnectivityState>();

            return services;
        }

        /// <summary>
        /// Registers HTTP-backed read-only repository implementations that call the server's Minimal
        /// API (see VideoForensics.WebApp/Api/MediaApiEndpoints.cs) instead of touching a local database
        /// or any provider directly - for a client host (MAUI) that talks to a remote server rather than
        /// being the server itself. Per §1's "only the server pulls from any provider" rule, no client
        /// host calling this method may also call AddVideoForensicsServerCore().
        /// </summary>
        public static IServiceCollection AddVideoForensicsClientApi(this IServiceCollection services, Uri serverAddress)
        {
            _ = services.AddServerLocationServices();

            // Register the paired-device auth handler as transient, then configure it as a global default
            // for all HTTP clients registered below. This single handler attaches the bearer token to every
            // outgoing request from all 17 Remote* classes without requiring individual auth logic in each one.
            _ = services.AddTransient<PairedDeviceAuthHandler>();
            _ = services.ConfigureHttpClientDefaults(http => http.AddHttpMessageHandler<PairedDeviceAuthHandler>());

            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IDeviceRepository, RemoteDeviceRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IMediaItemRepository, RemoteMediaItemRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IDeviceHealthWriteRepository, RemoteDeviceHealthRepository>(c => c.BaseAddress = serverAddress);
            services.AddScoped<VideoForensics.Core.Api.Contracts.Repositories.IDeviceHealthRepository, Remote.RemoteDeviceHealthDtoRepository>();
            _ = services.AddHttpClient<VideoForensics.Client.Ui.Shared.Contracts.ISignalAnalysisService, Remote.RemoteSignalAnalysisService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Client.Ui.Shared.Contracts.IBitrateAnalysisService, Remote.RemoteBitrateAnalysisService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Client.Ui.Shared.Contracts.IMediaBitrateSeriesSource, Remote.RemoteMediaBitrateSeriesSource>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IProviderAuthService, RemoteProviderAuthService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IMultiProviderAuthService, RemoteMultiProviderAuthService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IReportGenerationService, RemoteReportGenerationService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IEvidenceValidationService, RemoteEvidenceValidationService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IEvidenceValidationJobs, RemoteEvidenceValidationJobs>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IEvidenceExportService, RemoteEvidenceExportService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IBackupExportService, RemoteBackupExportService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IBackupImportService, RemoteBackupImportService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IDeviceTypedSettingsReader, RemoteDeviceTypedSettingsReader>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Providers.Common.Contracts.IDeviceControlService, RemoteDeviceControlService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IEventWriteRepository, RemoteEventRepository>(c => c.BaseAddress = serverAddress);
            services.AddScoped<VideoForensics.Core.Api.Contracts.Repositories.IEventRepository, Remote.RemoteEventDtoRepository>();
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IEventDetailRepository, RemoteEventDetailRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.ILegalHoldRepository, RemoteLegalHoldRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.ICaseRepository, RemoteCaseRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.ICaseNoteRepository, RemoteCaseNoteRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.ISyncScheduleRepository, Remote.RemoteSyncScheduleRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IOperatorRepository, Remote.RemoteOperatorRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.INoticeRepository, Remote.RemoteNoticeRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.INoticeDismissalRepository, Remote.RemoteNoticeDismissalRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.INoteRepository, RemoteNoteRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IJammingRepository, RemoteJammingRepository>(c => c.BaseAddress = serverAddress);            services.AddScoped<IJammingWriteRepository, Remote.RemoteJammingWriteRepository>();

            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IMediaFlagRepository, Remote.RemoteMediaFlagRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<ISnapshotCaptureWriteRepository, Remote.RemoteSnapshotCaptureRepository>(c => c.BaseAddress = serverAddress);
            services.AddScoped<VideoForensics.Core.Api.Contracts.Repositories.ISnapshotCaptureRepository, Remote.RemoteSnapshotCaptureDtoRepository>();
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IUserRepository, RemoteUserRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Core.Api.Contracts.Repositories.IProviderAccountRepository, RemoteProviderAccountRepository>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<Client.Common.Contracts.IAccountExportService, Remote.RemoteAccountExportService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IDeviceDiscoveryService, RemoteDeviceDiscoveryService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IEventAndConfigService, RemoteEventAndConfigService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IForensicsConfigurationService, RemoteForensicsConfigurationService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IReleaseChannelService, RemoteReleaseChannelService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IRingSelfTestService, RemoteRingSelfTestService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IStorageSettingsService, RemoteStorageSettingsService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<VideoForensics.Client.Ui.Shared.Services.IFolderBrowserEndpoint, Remote.RemoteFolderBrowserEndpoint>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<Client.Common.Contracts.IUpdateCheckService, Remote.RemoteUpdateCheckService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IMediaContentUrlProvider, Remote.RemoteMediaContentUrlProvider>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IMediaStillCaptureService, Remote.RemoteMediaStillCaptureService>(c => c.BaseAddress = serverAddress);            _ = services.AddHttpClient<VideoForensics.Client.Common.Contracts.ILiveStillCaptureService, Remote.RemoteLiveStillCaptureService>(c => c.BaseAddress = serverAddress);

            // IAdminOperatorService/ISecurityEventsService live in VideoForensics.Client.Common.Contracts,
            // not VideoForensics.Client.Hosting.Contracts (the "Contracts." shorthand above) - unlike the lockout/
            // two-factor policy services, these are also injected directly by Ui.Shared Razor pages (the
            // SuperAdmin operator picker, the Security Events page), and Ui.Shared cannot reference this
            // Hosting project (Hosting already depends on Ui.Shared for PairedSessionState) without a cycle.
            _ = services.AddHttpClient<IAdminOperatorService, Remote.RemoteAdminOperatorService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<ISecurityEventsService, Remote.RemoteSecurityEventsService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<INotificationPreferencesService, Remote.RemoteNotificationPreferencesService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<ILogViewerService, Remote.RemoteLogViewerService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<IChatService, RemoteChatService>(c => c.BaseAddress = serverAddress);
            _ = services.AddHttpClient<ILiveViewSessionService, Remote.RemoteLiveViewSessionService>(c => c.BaseAddress = serverAddress);

            // Ui.Shared's JammingPanel (Analyze page) injects this orchestrator directly. In client mode it runs over
            // the Remote* repositories. RSSI-history auto-detection uses the ranged IDeviceHealthWriteRepository.GetHistoryAsync
            // overload, which RemoteDeviceHealthRepository supports; the unranged overload stays unsupported on remote clients.
            _ = services.AddScoped<VideoForensics.Client.Core.Tools.JammingToolsOrchestrator>();
            _ = services.AddScoped<VideoForensics.Client.Common.Contracts.IJammingToolsOrchestrator>(sp => sp.GetRequiredService<VideoForensics.Client.Core.Tools.JammingToolsOrchestrator>());

            // Real-time push channel for download progress and urgent events (plan §6) - the caller
            // (MAUI or other client) is responsible for calling StartAsync() when a valid session
            // token is available and they wish to begin receiving updates.
            // The concrete hub is registered so RealtimeLiveViewSessionSource can reach its live-view members, which
            // IRealtimeHub does not expose. IRealtimeHub forwards to the same singleton, so there is still one connection.
            _ = services.AddSingleton<RealtimeHub>(sp => new RealtimeHub(serverAddress, sp));
            _ = services.AddSingleton<IRealtimeHub>(sp => sp.GetRequiredService<RealtimeHub>());
            _ = services.AddSingleton<IRealtimeStore>(sp => new RealtimeStore(sp.GetRequiredService<IRealtimeHub>()));
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IDownloadProgressSource, Remote.RemoteDownloadProgressSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IMaintenanceStatusSource, Remote.RemoteMaintenanceStatusSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.ISelfTestStatusSource, Remote.RemoteSelfTestStatusSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IThumbnailReadySource, Remote.RemoteThumbnailReadySource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IEvidenceChangedSource, Remote.RemoteEvidenceChangedSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IDeviceHealthChangedSource, Remote.RemoteDeviceHealthChangedSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IMediaFlagChangedSource, Remote.RemoteMediaFlagChangedSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.IConfigChangedSource, Remote.RemoteConfigChangedSource>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.INoticeFeed, Remote.RemoteNoticeFeed>();
            _ = services.AddSingleton<VideoForensics.Client.Ui.Shared.Contracts.ILiveViewSessionSource, RealtimeLiveViewSessionSource>();

            return services;
        }

        /// <summary>
        /// Runs the deferred startup sequence every server-tier host needs after the DI container is
        /// built: apply DB migrations, one-time backfill the Events table from legacy DownloadEvents
        /// history, and load persisted settings into the IForensicsConfiguration singleton.
        /// </summary>
        public static async Task InitializeVideoForensicsDataAsync(IServiceProvider services, ILogger logger, CancellationToken ct)
        {
            IDbContextFactory<VideoForensicsDbContext> dbFactory = services.GetRequiredService<IDbContextFactory<VideoForensicsDbContext>>();
            await DatabaseInitializer.InitializeAsync(dbFactory, logger, ct, services.GetServices<IReferenceDataSource>());

            // Operational logs (logs.db) are created on first run. Schema changes to them need migrations once they exist.
            IDbContextFactory<VideoForensicsLogsDbContext> logsFactory = services.GetRequiredService<IDbContextFactory<VideoForensicsLogsDbContext>>();
            await using VideoForensicsLogsDbContext logsDb = await logsFactory.CreateDbContextAsync(ct);
            _ = await logsDb.Database.EnsureCreatedAsync(ct);

            // Everything below resolves Scoped services (IAppSettingRepository, IDownloadEventRepository,
            // IMediaItemWriteRepository, IEventWriteRepository, IForensicsConfigurationService) - since the
            // registrations were fixed to be Scoped (see AddVideoForensicsServerCore), they can't be
            // resolved directly from the root `services` provider passed in here (that throws
            // "Cannot resolve scoped service ... from root provider" under strict scope validation,
            // which ASP.NET Core enables by default in the Development environment - caught by
            // actually running VideoForensics.Client.WebApp, not by any build). Create an explicit scope.
            using IServiceScope scope = services.CreateScope();
            IServiceProvider sp = scope.ServiceProvider;

            const string backfillFlagKey = "EventsBackfillFromDownloadEventsCompleted";
            IAppSettingRepository appSettingRepo = sp.GetRequiredService<IAppSettingRepository>();
            string? alreadyDone = await appSettingRepo.GetAsync(backfillFlagKey, ct);
            if (alreadyDone != "true")
            {
                IDownloadEventRepository downloadEventRepo = sp.GetRequiredService<IDownloadEventRepository>();
                IMediaItemWriteRepository mediaItemRepo = sp.GetRequiredService<IMediaItemWriteRepository>();
                IEventWriteRepository eventRepo = sp.GetRequiredService<IEventWriteRepository>();
                IUnitOfWork unitOfWork = sp.GetRequiredService<IUnitOfWork>();
                EventBackfillService backfillService = sp.GetRequiredService<EventBackfillService>();
                int count = await backfillService.BackfillFromDownloadEventsAsync(
                    downloadEventRepo, mediaItemRepo, eventRepo, unitOfWork, logger, ct);
                await appSettingRepo.SetAsync(backfillFlagKey, "true", ct);
                logger.LogInformation("Events backfill completed: {Count} record(s).", count);
            }

            IForensicsConfigurationService configService = sp.GetRequiredService<IForensicsConfigurationService>();
            ForensicsConfiguration appConfig = services.GetRequiredService<IForensicsConfiguration>() as ForensicsConfiguration
                ?? throw new InvalidOperationException("Configuration must be a ForensicsConfiguration instance");
            await ConfigurationLoader.LoadAndApplyAsync(configService, appConfig, logger, ct);

            // Seed a default SuperAdmin account if the Operators table is empty - but only when
            // explicitly opted into via VIDEOFORENSICS_ENABLE_DEFAULT_ADMIN=true (headless/scripted
            // deployments that can't drive a browser). By default this is left off: the interactive
            // /setup wizard (SetupEndpoints.cs) handles first-run admin creation instead, letting the
            // installing user pick their own username/password rather than getting the fixed
            // admin/ChangeMe123! account.
            IOperatorWriteRepository operatorRepo = sp.GetRequiredService<IOperatorWriteRepository>();
            bool enableDefaultAdmin = string.Equals(
                Environment.GetEnvironmentVariable("VIDEOFORENSICS_ENABLE_DEFAULT_ADMIN"),
                "true", StringComparison.OrdinalIgnoreCase);
            if (enableDefaultAdmin && await operatorRepo.IsEmptyAsync(ct))
            {
                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<VideoForensics.Data.Common.Entities.Operator>();
                var defaultAdmin = new VideoForensics.Data.Common.Entities.Operator
                {
                    Id = Guid.NewGuid(),
                    Username = "admin",
                    DisplayName = "Administrator",
                    FirstName = "Super",
                    LastName = "Admin",
                    Email = "admin@localhost.invalid",
                    Role = VideoForensics.Data.Common.Entities.OperatorRole.SuperAdmin,
                    IsApproved = true,
                    // Seeded only when the operator table is empty, so this is the first SuperAdmin and the primary one.
                    IsPrimarySuperAdmin = true,
                    Active = true,
                    MustChangePassword = true,
                    CreatedAtUtc = DateTime.UtcNow,
                    PasswordUpdatedAtUtc = DateTime.UtcNow,
                    SecurityStamp = Guid.NewGuid()
                };
                defaultAdmin.PasswordHash = passwordHasher.HashPassword(defaultAdmin, DefaultSuperAdminPassword);
                _ = await operatorRepo.AddAsync(defaultAdmin, ct);
                logger.LogWarning(
                    "No operators existed - seeded a default SuperAdmin account. Password: the fixed default documented in CLAUDE.md (DefaultSuperAdminPassword constant). You MUST sign in and change this password immediately."
                    );
            }
        }
    }
}
