using Microsoft.Extensions.Logging;

using System.Collections.Concurrent;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;

using VideoForensics.Core.Providers.Common.Contracts;
using VideoForensics.Core.Providers.Common.Services;
using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Matching;
using VideoForensics.Data.Common.Entities;
using VideoForensics.Data.Core.Contracts;
using VideoForensics.Providers.Ring.Exceptions;

[assembly: InternalsVisibleTo("VideoForensics.Providers.Ring.Tests")]

namespace VideoForensics.Providers.Ring.Services
{
    public class RingMediaDownloadService : IMediaDownloadService, IProviderSnapshotCapture
    {
        private readonly ILogger _logger;
        private readonly ISessionProvider _sessionProvider;
        private readonly IVideoForensicsDataClient _dataClient;
        private readonly IMediaMetadataTagger _metadataTagger;
        private DownloadStatus _currentStatus = new(IsDownloading: false, FilesCompleted: 0, FilesTotal: 0, BytesDownloaded: 0);

        // Per-item outcomes (one line per file, success or failure) queued as they happen so a
        // polling UI can show a live feed alongside the aggregate GetStatus() counters.
        private readonly ConcurrentQueue<string> _activityLog = new();

        // The catalog is static data, so the download path reads it directly rather than through a constructor change.
        private static readonly VideoForensics.Providers.Ring.Catalog.RingModelCatalog ModelCatalog = new();

        private const int MaxRetries = 3;
        private const int InitialDelayMs = 1000;
        private const int MaxDelayMs = 30000;

        // Files within a single device download concurrently (devices themselves stay sequential —
        // see the sync path's device loop — to keep the deliberate inter-device rate-limit backoff).
        // Configurable via SetMaxConcurrentDownloads (backed by IForensicsConfiguration.MaxConcurrentDownloads)
        // since Ring's per-account (not just per-connection) throttling means the right value varies
        // by account; 10 is a reasonable default.
        private int _maxConcurrentFileDownloads = 10;

        public void SetMaxConcurrentDownloads(int value)
        {
            if (value > 0)
            {
                _maxConcurrentFileDownloads = value;
            }
        }

        // Spaces Ring video requests with one pacer per provider account, so a rate limit on one account
        // slows only that account. Each pacer starts at _baseRequestInterval (set per run by SetRequestPacing);
        // a rate limit adds to that account's pacer, and the addition survives later SetRequestPacing calls.
        private readonly ConcurrentDictionary<Guid, MediaRequestPacer> _pacers = new();
        private TimeSpan _baseRequestInterval = TimeSpan.FromSeconds(1);

        // Name used in rate-limit alerts. The account GUID is never shown to the user or logged.
        private const string RingAccountDisplayName = "Ring account";
        private readonly INotificationDispatcher? _notificationDispatcher;

        // Persists the account's snapshot spacing after a new rate-limit incident. Null when the host has no schedule store.
        private readonly ISyncScheduleWriteRepository? _syncScheduleRepository;

        // Saved SnapshotIntervalMinutes per account, used as a spacing floor that SetRequestPacing must not drop below.
        // Loaded once per account per process (see EnsureStoredSpacingLoadedAsync); raised again after each saved incident.
        private readonly ConcurrentDictionary<Guid, TimeSpan> _storedSpacingFloors = new();
        private readonly ConcurrentDictionary<Guid, Lazy<Task>> _storedSpacingLoads = new();

        // Last Retry-After Ring asked for on a throttled video request, surfaced on DownloadResult.
        private TimeSpan? _lastRetryAfter;

        /// <inheritdoc />
        public void SetRequestPacing(int maxConcurrent, TimeSpan minRequestInterval)
        {
            SetMaxConcurrentDownloads(maxConcurrent);
            if (minRequestInterval >= TimeSpan.Zero)
            {
                _baseRequestInterval = minRequestInterval;
                foreach (KeyValuePair<Guid, MediaRequestPacer> entry in _pacers)
                {
                    entry.Value.MinInterval = ApplyStoredSpacingFloor(entry.Key, minRequestInterval + entry.Value.RateLimitPenalty);
                }
            }
        }

        /// <summary>Clock for pacers created after it is set. Null uses the system clock. Tests set it to drive hard-ban windows without sleeping.</summary>
        internal Func<DateTime>? PacerClock { get; set; }

        /// <summary>Returns the request pacer for one provider account, creating it on first use.</summary>
        internal MediaRequestPacer GetPacerForAccount(Guid accountId)
        {
            return _pacers.GetOrAdd(accountId, _ => new MediaRequestPacer(utcNow: PacerClock, minInterval: _baseRequestInterval));
        }

        /// <summary>Records a successful media request for one account, ending that account's rate-limit incident.</summary>
        internal void RecordMediaSuccess(Guid accountId)
        {
            GetPacerForAccount(accountId).MarkRequestSucceeded();
        }

        /// <summary>
        /// Handles one 429 from Ring for <paramref name="accountId"/>: pauses that account's media requests for Retry-After
        /// (60 seconds when absent). A new rate-limit incident also adds a second to its spacing and raises an alert naming the
        /// account; 429s inside an ongoing incident only extend the pause. A hard ban pauses the account for 15 or 30 minutes
        /// (see <see cref="MediaRequestPacer.RecordHardBan"/>), adds no spacing, and alerts once per ban window.
        /// </summary>
        internal async Task RecordThrottledAsync(Guid accountId, ThrottledException ex, CancellationToken cancellationToken)
        {
            MediaRequestPacer pacer = GetPacerForAccount(accountId);

            if (ex.IsHardBan)
            {
                MediaRequestPacer.HardBanOutcome ban = pacer.RecordHardBan(ex.RetryAfter);
                _logger.LogWarning("{AccountName} is under a hard ban from Ring; pausing media requests for {PauseMinutes} minutes",
                    RingAccountDisplayName, ban.Pause.TotalMinutes);

                if (!ban.AlertRaised)
                {
                    return;
                }

                await DispatchRateLimitAlertAsync(
                    $"{RingAccountDisplayName} is under a hard ban from Ring. Media requests are paused for {ban.Pause.TotalMinutes:0} minutes.",
                    cancellationToken);
                return;
            }

            // Read before RecordRateLimited: that call already adds the incident's second, and the saved value must be based on the spacing before it.
            TimeSpan spacingBeforeIncident = pacer.MinInterval;
            bool newIncident = pacer.RecordRateLimited(ex.RetryAfter);
            TimeSpan pause = ex.RetryAfter ?? MediaRequestPacer.DefaultRateLimitPause;
            _logger.LogWarning("{AccountName} was rate limited by Ring; pausing media requests for {PauseSeconds}s and spacing them {IntervalSeconds}s apart",
                RingAccountDisplayName, pause.TotalSeconds, pacer.MinInterval.TotalSeconds);

            // Only the first 429 of an incident alerts; retries that hit 429 again while it lasts are logged, not alerted.
            if (!newIncident)
            {
                return;
            }

            await SaveSnapshotIntervalAfterIncidentAsync(accountId, spacingBeforeIncident, cancellationToken);

            await DispatchRateLimitAlertAsync(
                $"{RingAccountDisplayName} was rate limited by Ring. Media requests are paused for {pause.TotalSeconds:0} seconds and spacing is now {pacer.MinInterval.TotalSeconds:0} seconds.",
                cancellationToken);
        }

        /// <summary>
        /// Runs one snapshot capture attempt: trigger a fresh frame, wait <paramref name="settleDelay"/>, then read the latest frame.
        /// Both provider calls take a turn on this account's pacer, so they share its spacing and rate-limit pause with downloads.
        /// A 429 or hard ban goes through <see cref="RecordThrottledAsync"/>, and the attempt comes back with status 429.
        /// </summary>
        /// <remarks>
        /// The status of the latest-snapshot read is the real HTTP status Ring returned. A failed trigger reports the status carried by the thrown exception.
        /// </remarks>
        public async Task<SnapshotCaptureAttempt> CaptureAsync(Guid providerAccountId, string providerDeviceId, Guid deviceId, TimeSpan settleDelay, CancellationToken cancellationToken)
        {
            if (!int.TryParse(providerDeviceId, out int doorbotId))
            {
                throw new ArgumentException("Ring device ids are numeric.", nameof(providerDeviceId));
            }

            Session session = _sessionProvider.GetSession(providerAccountId)
                ?? throw new InvalidOperationException("No active Ring session for this account. Restore its credentials before capturing.");
            MediaRequestPacer pacer = GetPacerForAccount(providerAccountId);

            try
            {
                await pacer.WaitTurnAsync(cancellationToken);
                await RequestFreshSnapshotAsync(session, doorbotId);
                _logger.LogDebug("Snapshot capture for {AccountName}: fresh frame requested for device {DeviceId}, settling for {SettleSeconds}s",
                    RingAccountDisplayName, providerDeviceId, settleDelay.TotalSeconds);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning("Snapshot capture for {AccountName}: fresh-frame request failed for device {DeviceId}: {ExceptionType}",
                    RingAccountDisplayName, providerDeviceId, ex.GetType().Name);
                return await ClassifySnapshotFailureAsync(providerAccountId, ex, cancellationToken);
            }

            await Task.Delay(settleDelay, cancellationToken);

            try
            {
                HttpUtility.DownloadResult snapshot = await ReadLatestSnapshotWithRetryAsync(session, doorbotId, pacer, cancellationToken);
                if (snapshot.Status == HttpStatusCode.TooManyRequests)
                {
                    // Same path as a thrown 429: record the throttle, then report 429 with the pause.
                    return await ClassifySnapshotFailureAsync(providerAccountId,
                        new ThrottledException { StatusCode = snapshot.Status, RetryAfter = snapshot.RetryAfter }, cancellationToken);
                }

                RecordMediaSuccess(providerAccountId);
                SnapshotCaptureAttempt attempt = ClassifySnapshotResponse((int)snapshot.Status, snapshot.Bytes);
                (Guid? healthId, bool? connected) = await RecordSnapshotHealthAsync(session, providerDeviceId, deviceId, cancellationToken);
                return attempt with { DeviceHealthId = healthId, Connected = connected };
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return await ClassifySnapshotFailureAsync(providerAccountId, ex, cancellationToken);
            }
        }

        /// <summary>
        /// Reads the device's health from Ring's device list and records it against the device, so every snapshot capture has a
        /// health row to link to and a connected reading for the device's online state. Best-effort: a failure is logged and the
        /// capture still reports its snapshot result.
        /// </summary>
        private async Task<(Guid? HealthId, bool? Connected)> RecordSnapshotHealthAsync(Session session, string providerDeviceId, Guid deviceId, CancellationToken ct)
        {
            try
            {
                Entities.Devices? devices = await GetDevicesForHealthAsync(session, ct);
                Entities.DeviceHealth? health = DeviceHealthMatcher.FindDeviceHealth(devices, providerDeviceId);
                if (health == null)
                {
                    return (null, null);
                }

                Data.Common.Entities.DeviceHealth deviceHealth = BuildDeviceHealth(health, deviceId, DateTime.UtcNow);
                _ = await _dataClient.RecordDeviceHealthAsync(deviceHealth, ct);
                return (deviceHealth.Id, deviceHealth.IsOnline);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning("Could not record the health reading for a snapshot of device {DeviceId}: {ExceptionType}", providerDeviceId, ex.GetType().Name);
                return (null, null);
            }
        }

        /// <summary>Largest number of latest-snapshot reads one capture makes before it reports the last status.</summary>
        internal const int MaxSnapshotReads = 4;

        /// <summary>
        /// Reads the latest frame. Ring answers 404 until the refreshed frame is built, so a 404 is read again after a growing
        /// wait (2s, 4s, 6s). Any other status is returned at once. Every read takes a turn on the account's pacer.
        /// </summary>
        /// <remarks>The wait is taken before each re-read, so the first read follows the settle delay that the capture already applied.</remarks>
        private async Task<HttpUtility.DownloadResult> ReadLatestSnapshotWithRetryAsync(Session session, int doorbotId, MediaRequestPacer pacer, CancellationToken cancellationToken)
        {
            int read = 0;
            HttpUtility.DownloadResult snapshot;
            do
            {
                if (read > 0)
                {
                    await DelaySnapshotRetryAsync(TimeSpan.FromSeconds(2 * read), cancellationToken);
                }

                await pacer.WaitTurnAsync(cancellationToken);
                snapshot = await ReadLatestSnapshotAsync(session, doorbotId, cancellationToken);
                read++;
                _logger.LogDebug("Snapshot read {ReadNumber} for device {DeviceId}: HTTP {HttpStatus}, {Bytes} bytes",
                    read, doorbotId, (int)snapshot.Status, snapshot.Bytes?.Length ?? 0);
            }
            while (snapshot.Status == HttpStatusCode.NotFound && read < MaxSnapshotReads);

            if (snapshot.Status == HttpStatusCode.NotFound)
            {
                // Ring still has no frame after every re-read. The device is then marked offline by the capture service.
                _logger.LogWarning("Snapshot for device {DeviceId} still 404 after {ReadCount} reads", doorbotId, read);
            }

            return snapshot;
        }

        /// <summary>
        /// Reads the latest frame once. Virtual so tests can script the status sequence, because <see cref="Session"/> cannot be mocked for this call.
        /// </summary>
        protected virtual Task<HttpUtility.DownloadResult> ReadLatestSnapshotAsync(Session session, int doorbotId, CancellationToken cancellationToken)
        {
            return session.GetLatestSnapshotWithStatus(doorbotId, cancellationToken);
        }

        /// <summary>
        /// Waits before a latest-snapshot re-read. Virtual so tests run without real waits.
        /// </summary>
        protected virtual Task DelaySnapshotRetryAsync(TimeSpan delay, CancellationToken cancellationToken)
        {
            return Task.Delay(delay, cancellationToken);
        }

        /// <summary>
        /// Maps the real HTTP status and body of a latest-snapshot read to an attempt. Only a 200 with a JPEG body carries an image;
        /// any other status is recorded as Ring returned it, with no image.
        /// </summary>
        internal static SnapshotCaptureAttempt ClassifySnapshotResponse(int status, byte[] body)
        {
            bool isImage = status == 200 && HasJpegSignature(body);
            return new SnapshotCaptureAttempt(status, isImage ? body : null, null);
        }

        /// <summary>True when the bytes start with the JPEG SOI marker (FF D8 FF).</summary>
        internal static bool HasJpegSignature(byte[] body)
        {
            return body.Length >= 3 && body[0] == 0xFF && body[1] == 0xD8 && body[2] == 0xFF;
        }

        /// <summary>
        /// Maps a failed snapshot call to an attempt. A rate limit or hard ban is first recorded through <see cref="RecordThrottledAsync"/>,
        /// then reported as 429 with the pause the account must respect. Errors that carry no HTTP status return a null status.
        /// </summary>
        /// <summary>
        /// Reads a 429 that surfaced as an unexpected outcome (the snapshot update PUT reports it that way) as the rate limit it is,
        /// so the capture path pauses the account for it. Null for every other failure.
        /// </summary>
        internal static ThrottledException? AsRateLimit(Exception ex)
        {
            return ex is UnexpectedOutcomeException { ReturnedStatusCode: HttpStatusCode.TooManyRequests }
                ? new ThrottledException { StatusCode = HttpStatusCode.TooManyRequests }
                : null;
        }

        private async Task<SnapshotCaptureAttempt> ClassifySnapshotFailureAsync(Guid accountId, Exception ex, CancellationToken cancellationToken)
        {
            ex = AsRateLimit(ex) ?? ex;
            switch (ex)
            {
                case ThrottledException throttled:
                    await RecordThrottledAsync(accountId, throttled, cancellationToken);
                    // Hard bans use the longer repeat pause, which is the safe bound when the exact ban length is not known here.
                    TimeSpan pause = throttled.IsHardBan
                        ? MediaRequestPacer.RepeatHardBanPause
                        : throttled.RetryAfter ?? MediaRequestPacer.DefaultRateLimitPause;
                    return new SnapshotCaptureAttempt(429, null, pause);
                case UnexpectedOutcomeException outcome:
                    _logger.LogWarning("Snapshot capture for {AccountName} got HTTP {HttpStatus} from Ring", RingAccountDisplayName, (int)outcome.ReturnedStatusCode);
                    return new SnapshotCaptureAttempt((int)outcome.ReturnedStatusCode, null, null);
                case DeviceUnknownException unknown:
                    _logger.LogWarning("Snapshot capture for {AccountName}: Ring does not know the device (HTTP {HttpStatus})",
                        RingAccountDisplayName, (int)(unknown.StatusCode ?? System.Net.HttpStatusCode.NotFound));
                    return new SnapshotCaptureAttempt((int)(unknown.StatusCode ?? System.Net.HttpStatusCode.NotFound), null, null);
                default:
                    _logger.LogWarning("Snapshot capture for {AccountName} failed without an HTTP status: {ExceptionType}",
                        RingAccountDisplayName, ex.GetType().Name);
                    return new SnapshotCaptureAttempt(null, null, null);
            }
        }

        /// <summary>
        /// Saves one minute more than the account's current snapshot spacing as its SnapshotIntervalMinutes. The current spacing is the
        /// stored value when set, otherwise the pacer's spacing before this incident, rounded up to a whole minute. Failures are logged,
        /// never thrown, so a settings write cannot fail the download that triggered it.
        /// </summary>
        private async Task SaveSnapshotIntervalAfterIncidentAsync(Guid accountId, TimeSpan spacingBeforeIncident, CancellationToken cancellationToken)
        {
            if (_syncScheduleRepository == null)
            {
                return;
            }

            try
            {
                SyncSchedule? schedule = await _syncScheduleRepository.GetByProviderAccountIdAsync(accountId, cancellationToken);
                int currentMinutes = schedule?.SnapshotIntervalMinutes ?? Math.Max(1, (int)Math.Ceiling(spacingBeforeIncident.TotalMinutes));
                int raisedMinutes = currentMinutes + 1;
                await _syncScheduleRepository.SetSnapshotIntervalMinutesAsync(accountId, raisedMinutes, cancellationToken);
                _storedSpacingFloors[accountId] = TimeSpan.FromMinutes(raisedMinutes);
                _logger.LogInformation("{AccountName} snapshot interval raised to {IntervalMinutes} min after a rate limit",
                    RingAccountDisplayName, raisedMinutes);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError("Could not save the snapshot interval for {AccountName} after a rate limit: {Message} ({ErrorType})", RingAccountDisplayName, ex.Message, ex.GetType().Name);
            }
        }

        /// <summary>
        /// Loads the account's saved SnapshotIntervalMinutes once per process and raises its pacer to at least that spacing, so a
        /// restart keeps the spacing the last rate-limit incident saved. Concurrent callers share one load. A load that fails is
        /// logged and not retried in this process; the pacer keeps its base spacing.
        /// </summary>
        private Task EnsureStoredSpacingLoadedAsync(Guid accountId, CancellationToken cancellationToken)
        {
            if (_syncScheduleRepository == null || accountId == Guid.Empty)
            {
                return Task.CompletedTask;
            }

            // Lazy so that when two downloads race, only the stored entry's task ever runs the repository read.
            Lazy<Task> load = _storedSpacingLoads.GetOrAdd(accountId, _ => new Lazy<Task>(() => LoadStoredSpacingAsync(accountId, cancellationToken)));
            return load.Value;
        }

        private async Task LoadStoredSpacingAsync(Guid accountId, CancellationToken cancellationToken)
        {
            try
            {
                SyncSchedule? schedule = await _syncScheduleRepository!.GetByProviderAccountIdAsync(accountId, cancellationToken);
                int? storedMinutes = schedule?.SnapshotIntervalMinutes;
                if (storedMinutes is not > 0)
                {
                    return;
                }

                _storedSpacingFloors[accountId] = TimeSpan.FromMinutes(storedMinutes.Value);
                MediaRequestPacer pacer = GetPacerForAccount(accountId);
                pacer.MinInterval = ApplyStoredSpacingFloor(accountId, pacer.MinInterval);
                _logger.LogInformation("{AccountName} spacing restored to {IntervalMinutes} min from the saved snapshot interval",
                    RingAccountDisplayName, storedMinutes.Value);
            }
            catch (OperationCanceledException)
            {
                // Forget the cancelled load so a later download can retry it.
                _ = _storedSpacingLoads.TryRemove(accountId, out _);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError("Could not load the saved snapshot interval for {AccountName}; keeping base spacing: {Message} ({ErrorType})", RingAccountDisplayName, ex.Message, ex.GetType().Name);
            }
        }

        /// <summary>Returns the larger of <paramref name="spacing"/> and the account's saved floor, so a saved spacing is never lowered.</summary>
        private TimeSpan ApplyStoredSpacingFloor(Guid accountId, TimeSpan spacing)
        {
            return _storedSpacingFloors.TryGetValue(accountId, out TimeSpan floor) && floor > spacing ? floor : spacing;
        }

        /// <summary>Raises the ProviderRateLimited alert with the given details. Dispatch failures are logged, never thrown.</summary>
        private async Task DispatchRateLimitAlertAsync(string details, CancellationToken cancellationToken)
        {
            if (_notificationDispatcher == null)
            {
                return;
            }

            try
            {
                await _notificationDispatcher.DispatchAsync(
                    new NotificationEvent(
                        EventType: "ProviderRateLimited",
                        TimestampUtc: DateTime.UtcNow,
                        OperatorId: null,
                        PairedDeviceId: null,
                        SourceIp: null,
                        Details: details,
                        Audience: NotificationAudience.AdminsOnly,
                        Severity: NoticeSeverity.Alert),
                    cancellationToken);
            }
            catch (Exception notifEx) when (notifEx is not OperationCanceledException)
            {
                _logger.LogWarning("Failed to dispatch rate limit alert for {AccountName}: {Message} ({ErrorType})", RingAccountDisplayName, notifEx.Message, notifEx.GetType().Name);
            }
        }

        // Guards _currentStatus and the per-device counters below while multiple file downloads for
        // the same device update them concurrently.
        private readonly object _statusLock = new();
        /// <summary>Devices whose snapshot returned a non-image body and has not yet returned an image. Used to warn once, not every pull.</summary>
        private readonly ConcurrentDictionary<string, DateTime> _snapshotNonImageWarnedUtc = new();

        /// <summary>Length of the window in which a device's non-image warning is logged once. The snapshot sync sets it to the roll-up interval.</summary>
        private TimeSpan _snapshotWarningWindow = TimeSpan.FromMinutes(15);

        // How many files are actively being fetched from Ring right now (as opposed to skipped
        // because they already exist on disk) — surfaced via DownloadStatus.ActiveConnections.
        private int _activeDownloads;

        private static void InterlockedMax(ref int target, int candidate)
        {
            int initial;
            do
            {
                initial = Volatile.Read(ref target);
                if (candidate <= initial)
                {
                    return;
                }
            } while (Interlocked.CompareExchange(ref target, candidate, initial) != initial);
        }

        // GetDoorbotsHistory returns the FULL account history (all devices), not just one device's.
        // Cache it so a sequential per-device download loop doesn't re-fetch the same data N times.
        private readonly SemaphoreSlim _historyCacheLock = new(1, 1);
        private DateTime? _cachedHistoryStart;
        private DateTime? _cachedHistoryEnd;
        private List<Entities.DoorbotHistoryEvent>? _cachedHistoryEvents;

        // Cache the User/Account/Location identity resolution so we only do it once per process.
        // _cachedProviderAccountId is primed by the caller via SetActiveProviderAccountId before any
        // download starts - without that, this used to always fall back to finding-or-creating a
        // synthetic "Ring"/"default" account, silently attributing every download to the wrong
        // account regardless of which one was actually authenticated. _locationIdCache is keyed by
        // the device's real provider location id (not a single field) since an account can have more
        // than one location - a single cached value meant every device after the first got its DB
        // record silently relocated to whichever location the first device resolved to.
        private readonly SemaphoreSlim _identityResolutionLock = new(1, 1);
        private Guid? _cachedProviderAccountId;
        private readonly ConcurrentDictionary<string, Guid> _locationIdCache = new();

        // Per-device Guid cache to avoid redundant EnsureDeviceAsync calls for the same providerDeviceId
        private readonly ConcurrentDictionary<string, Guid> _deviceIdCache = new();

        // Transfer rate tracking: rolling average over 5-second window
        private DateTime _rateWindowStart = DateTime.UtcNow;
        private long _rateWindowBytes = 0;

        // Ring only exposes battery/connectivity health on the device-list response (ring_devices),
        // never on history/ding events (see DoorbotHistoryEvent.Doorbot's doc comment) - so capturing
        // it means its own fetch, cached like GetHistoryEventsAsync's cache above so a sequential
        // per-device download loop doesn't re-fetch the whole account's device list for every device.
        private static readonly TimeSpan HealthCacheTtl = TimeSpan.FromSeconds(30);
        private readonly SemaphoreSlim _healthCacheLock = new(1, 1);
        private Entities.Devices? _cachedHealthDevices;
        private DateTime _cachedHealthDevicesAt;

        // Thread-safe atomic increment for peak active downloads (diagnostic tracking)
        private int _peakActiveDownloadsForBatch;

        private readonly IMediaPathResolver _mediaPaths;
        private readonly IReferenceDataCache? _referenceCache;

        public RingMediaDownloadService(ILogger logger, ISessionProvider sessionProvider, IVideoForensicsDataClient dataClient, IMediaMetadataTagger? metadataTagger = null,
            INotificationDispatcher? notificationDispatcher = null, ISyncScheduleWriteRepository? syncScheduleRepository = null,
            IMediaPathResolver? mediaPaths = null, IReferenceDataCache? referenceCache = null)
        {
            _mediaPaths = mediaPaths ?? PassThroughMediaPathResolver.Instance;
            _referenceCache = referenceCache;
            _logger = logger;
            _sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
            _dataClient = dataClient ?? throw new ArgumentNullException(nameof(dataClient));
            _metadataTagger = metadataTagger ?? new FfmpegMediaMetadataTagger(logger);
            _notificationDispatcher = notificationDispatcher;
            _syncScheduleRepository = syncScheduleRepository;
        }

        public async Task<int> GetMatchedEventCountAsync(string deviceId, DateTime startDate, DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            Session? session = _sessionProvider.GetSession(_cachedProviderAccountId ?? Guid.Empty);
            if (session == null)
            {
                return 0;
            }

            // Reuses GetHistoryEventsAsync's per-(startDate,endDate) cache, so when this device's
            // resolved range matches a range already fetched (e.g. another device with the same
            // watermark), no extra API call happens here.
            List<Entities.DoorbotHistoryEvent> events = await GetHistoryEventsAsync(session, startDate, endDate);
            return events.Count(e => e.Doorbot?.Id.ToString() == deviceId);
        }

        public DateTime? GetRateLimitBanUntilUtc()
        {
            return Session.GetRateLimitBanUntilUtc();
        }

        public void OverrideRateLimitBan()
        {
            Session.OverrideRateLimitBan();
        }

        public bool IsHistoryCached(DateTime startDate, DateTime endDate)
        {
            // No lock: this is a best-effort hint for a caller deciding whether to skip an inter-
            // device delay, not a correctness-critical read - a stale answer just means one call
            // waits (or doesn't) a few seconds longer/shorter than strictly necessary.
            return _cachedHistoryEvents != null && _cachedHistoryStart.HasValue && _cachedHistoryEnd.HasValue &&
                   startDate >= _cachedHistoryStart.Value && endDate <= _cachedHistoryEnd.Value;
        }

        public async Task<DownloadResult> DownloadVideosAsync(string deviceId, string outputPath, DateTime startDate,
            DateTime endDate, string? providerLocationId = null, CancellationToken cancellationToken = default)
        {
            // Hoisted above the try so the catch can log it; assigned once history is read (events carry the camera name).
            string deviceName = deviceId;
            try
            {
                _logger.LogDebug("Downloading videos for device {DeviceId} from {StartDate} to {EndDate}",
                    deviceId, startDate, endDate);

                Guid accountId = _cachedProviderAccountId ?? Guid.Empty;
                // Must run before the first pacer turn so the saved spacing applies to this run's first request.
                await EnsureStoredSpacingLoadedAsync(accountId, cancellationToken);

                Session? session = _sessionProvider.GetSession(accountId);
                if (session == null)
                {
                    _logger.LogError("Not authenticated: Session is null");
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: "Download failed: not authenticated"
                    );
                }

                List<Entities.DoorbotHistoryEvent> events = await GetHistoryEventsAsync(session, startDate, endDate);
                var relevantEvents = events.Where(e => e.Doorbot?.Id.ToString() == deviceId).ToList();

                // Track the latest successfully downloaded event's timestamp for watermark advancement
                DateTime latestSuccessfulTime = startDate;

                _logger.LogDebug(
                    "History returned {TotalEvents} total event(s) for the account; {MatchCount} matched deviceId {DeviceId}. Sample doorbot ids in history: {Sample}",
                    events.Count, relevantEvents.Count, deviceId,
                    string.Join(", ", events.Select(e => e.Doorbot?.Id).Distinct().Take(5)));

                int downloadedFiles = 0;
                long downloadedBytes = 0L;
                int metadataFilesWritten = 0;
                int mediaFilesValidated = 0;
                var validatedFiles = new List<string>();
                bool rateLimited = false;
                int otherItemFailures = 0;
                int permanentlySkipped = 0;
                int alreadyPresentFiles = 0;
                int throttledItems = 0;

                _activeDownloads = 0;
                _peakActiveDownloadsForBatch = 0;
                _currentStatus = _currentStatus with { IsDownloading = true, FilesTotal = relevantEvents.Count, FilesCompleted = 0, BytesDownloaded = 0, ActiveConnections = 0 };

                // Resolve and cache the device once at batch start to avoid per-item lookups.
                // This ensures all watermark updates within the batch operate on consistent device state.
                (string? deviceKind, bool? deviceOnline) = await ResolveDeviceStateAsync(session, deviceId, cancellationToken);
                RingDeviceDetails? deviceDetails = await ResolveDeviceDetailsAsync(session, deviceId, cancellationToken);
                deviceName = relevantEvents.FirstOrDefault()?.Doorbot?.Description ?? deviceId;
                Guid deviceGuid = await EnsureDeviceIdentityAsync(deviceId, deviceName, providerLocationId, deviceKind, deviceOnline, cancellationToken, timeZoneId: deviceDetails?.TimeZone, deviceFields: deviceDetails?.DeviceFields);

                // Capture battery/connectivity telemetry once per batch (not once per event -
                // it's the same reading for the whole run). Never fails the actual video download;
                // this is purely so gap-analysis can later explain a gap as "battery was low" with
                // real data instead of guessing.
                await CaptureDeviceHealthSnapshotAsync(session, deviceId, deviceName, deviceGuid, cancellationToken);

                // Cancels the in-flight batch either on real caller cancellation or the moment any
                // one file hits a rate limit — matching the previous sequential loop's "stop on
                // first rate limit" behavior, but without blocking files already in flight.
                using var rateLimitCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                using var concurrencySemaphore = new SemaphoreSlim(_maxConcurrentFileDownloads, _maxConcurrentFileDownloads);
                // Events already on disk skip the download semaphore, so every one of them would re-record its event at once
                // and queue behind the single database write gate. A small gate keeps that burst from timing out other writers.
                using var existingEventUpsertGate = new SemaphoreSlim(MaxConcurrentExistingEventUpserts, MaxConcurrentExistingEventUpserts);


                try
                {
                    // Every event's Events row is written in one transaction before any download starts. One commit per page
                    // instead of one per concurrent task: those queued behind the write gate and timed out, and their rows were lost.
                    Dictionary<Entities.DoorbotHistoryEvent, DiscoveryOutcome> discoveries =
                        await RecordDiscoveriesAsync(relevantEvents, deviceId, deviceGuid, rateLimitCts.Token);

                    IEnumerable<Task> downloadTasks = relevantEvents.Select(async (@event) =>
                    {
                        if (rateLimitCts.Token.IsCancellationRequested)
                        {
                            return;
                        }

                        string cameraName = @event.Doorbot?.Description ?? deviceId;
                        string eventType = @event.Kind ?? "video";
                        // The file name carries the detection type (motion-person); the stored event type stays Ring's raw kind.
                        string fileTypeSegment = MediaFileNamer.FormatEventTypeSegment(@event.Kind, CvDetectionTypes(@event));
                        string fileName = Path.Combine(outputPath,
                            MediaFileNamer.FormatMediaFileName(cameraName, @event.CreatedAtDateTime ?? DateTime.UtcNow, fileTypeSegment, "mp4"));
                        // The Events row and download key use the string ding id. The doorbot id equals the ding id exactly, so a row with no exact match is skipped.
                        // Discovery (the Events row) was recorded for the whole page before the downloads started.
                        DiscoveryOutcome discovery = discoveries[@event];
                        if (!discovery.Matched)
                        {
                            return;
                        }

                        string eventIdStr = discovery.DingId;
                        DateTime eventOccurredAtUtc = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime();
                        int previousAttemptCount = 0;
                        DownloadEvent? existingRecord = null;
                        Guid eventDbId = discovery.EventDbId;

                        // Use the device GUID resolved at batch start; all events are for this same device
                        // (filtered by deviceId above). Avoids per-item redundant lookups.

                        // Everything below runs per-item with explicit concurrency control. An unhandled
                        // exception here (e.g. a bad DB round-trip or a filesystem error on the "already
                        // downloaded" check) is wrapped so a single bad item can only fail itself.
                        try
                        {
                            // Check both filesystem and DB for existing download. The DB flag alone is not
                            // trustworthy — it can be true while the file itself is missing (deleted, moved,
                            // or downloaded to a different output path in a prior run). Only skip the
                            // network call when the file is actually present on disk; otherwise fall through
                            // and redownload it, even though the DB says it was already downloaded.
                            existingRecord = await _dataClient.GetDownloadEventAsync(deviceGuid, eventIdStr, rateLimitCts.Token);

                            // An event downloaded earlier is found by its stored path, not by recomputing its name. The name
                            // carries the detection type, which can be added after the first download, and files can be renamed
                            // later; recomputing would make such a clip look missing and download it a second time.
                            if (existingRecord is not null)
                            {
                                string? storedPath = await _dataClient.GetDownloadedMediaPathAsync(deviceGuid, eventIdStr, rateLimitCts.Token);
                                if (storedPath is not null)
                                {
                                    string storedAbsolute = await _mediaPaths.ToAbsoluteAsync(storedPath, rateLimitCts.Token);
                                    if (File.Exists(storedAbsolute) && new FileInfo(storedAbsolute).Length > 0)
                                    {
                                        fileName = storedAbsolute;
                                    }
                                }
                            }

                            bool existsOnDisk = File.Exists(fileName) && new FileInfo(fileName).Length > 0;
                            previousAttemptCount = existingRecord?.AttemptCount ?? 0;

                            // A record with Success=false and no attempt limit reached means a prior run
                            // hit a permanent failure (e.g. Ring reports the recording no longer exists —
                            // DeviceUnknownException/HTTP 404) rather than a transient one. Retrying an item
                            // that will never succeed just burns an API call and reappears in "N more matched
                            // but not downloaded" forever. Cap retries instead of never retrying at all, in
                            // case the recording becomes available again later or the failure was transient.
                            if (existingRecord is { Success: false, AttemptCount: >= MaxRetries } && !existsOnDisk)
                            {
                                _ = Interlocked.Increment(ref permanentlySkipped);
                                _activityLog.Enqueue($"[dim]⊘ {EscapeMarkup(Path.GetFileName(fileName))}: skipped, failed permanently after {existingRecord.AttemptCount} attempt(s) ({EscapeMarkup(existingRecord.ErrorMessage ?? "unknown error")})[/]");
                                return;
                            }

                            if (existingRecord != null && !existsOnDisk)
                            {
                                _logger.LogInformation("Event {EventId} is marked downloaded in the database but {FileName} is missing on disk; redownloading", eventIdStr, SanitizeForLog(fileName));
                            }

                            if (existsOnDisk)
                            {
                                long existingSize = new FileInfo(fileName).Length;

                                // Compute hash for existing file if it exists on disk
                                string? sha256Hash = null;
                                {
                                    try
                                    {
                                        await using FileStream hashStream = File.OpenRead(fileName);
                                        byte[] hashBytes = await SHA256.HashDataAsync(hashStream, rateLimitCts.Token);
                                        sha256Hash = BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError("Failed to compute hash for existing file {FileName}: {Message} ({ErrorType})", SanitizeForLog(fileName), ex.Message, ex.GetType().Name);
                                    }
                                }

                                bool wroteMetadata = !File.Exists(Path.ChangeExtension(fileName, ".json")) &&
                                    WriteMetadataFile(fileName, deviceId, @event, existingSize, "mp4", eventDbId);

                                if (wroteMetadata)
                                {
                                    _ = await _metadataTagger.TagEventIdAsync(fileName, eventDbId, rateLimitCts.Token);
                                }

                                if (sha256Hash != null && await UnchangedStoredEventAsync(deviceGuid, eventIdStr, sha256Hash, @event, rateLimitCts.Token) is null)
                                {
                                    await existingEventUpsertGate.WaitAsync(rateLimitCts.Token);
                                    try
                                    {
                                        _ = await UpsertEventRecordAsync(deviceGuid, cameraName, eventIdStr, eventType, eventOccurredAtUtc,
                                            @event.SnapshotUrl, downloadedAtUtc: DateTime.UtcNow, hash: sha256Hash, rateLimitCts.Token, apiResponse: @event);
                                    }
                                    finally
                                    {
                                        _ = existingEventUpsertGate.Release();
                                    }
                                }

                                lock (_statusLock)
                                {
                                    downloadedFiles++;
                                    alreadyPresentFiles++;
                                    downloadedBytes += existingSize;
                                    mediaFilesValidated++;
                                    validatedFiles.Add(fileName);
                                    if (wroteMetadata)
                                    {
                                        metadataFilesWritten++;
                                    }

                                    RecordBytesForRate(existingSize);

                                    _currentStatus = _currentStatus with
                                    {
                                        FilesCompleted = downloadedFiles,
                                        BytesDownloaded = downloadedBytes,
                                        CurrentFile = fileName,
                                        ActiveConnections = Volatile.Read(ref _activeDownloads)
                                    };

                                    // Update watermark for existing files too, so if batch fails later,
                                    // we don't re-attempt files we've already validated
                                    DateTime eventTime = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime();
                                    if (eventTime > latestSuccessfulTime)
                                    {
                                        latestSuccessfulTime = eventTime;
                                    }
                                }

                                _logger.LogInformation("Media file {FileName} already exists ({Bytes} bytes); skipped download", SanitizeForLog(Path.GetFileName(fileName)), existingSize);
                                _activityLog.Enqueue($"[dim]○[/] {Path.GetFileName(fileName)} ({FormatBytes(existingSize)}) already exists");
                                return;
                            }
                        }
                        catch (OperationCanceledException) when (rateLimitCts.Token.IsCancellationRequested)
                        {
                            return;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError("Failed to check existing download for event {EventId}: {Message} ({ErrorType})", @event.Id, ex.Message, ex.GetType().Name);
                            _activityLog.Enqueue($"[red]✗[/] event {@event.Id}: {EscapeMarkup(ex.Message)}");
                            return;
                        }

                        // Acquire semaphore slot before fetching from Ring
                        bool acquiredSemaphore = false;
                        try
                        {
                            await concurrencySemaphore.WaitAsync(rateLimitCts.Token);
                            acquiredSemaphore = true;
                        }
                        catch (OperationCanceledException) when (rateLimitCts.Token.IsCancellationRequested)
                        {
                            _activityLog.Enqueue($"[yellow]⊘[/] {Path.GetFileName(fileName)} cancelled");
                            return;
                        }

                        try
                        {
                            int concurrentNow = Interlocked.Increment(ref _activeDownloads);
                            InterlockedMax(ref _peakActiveDownloadsForBatch, concurrentNow);
                            bool fetchedWithoutThrottle;
                            try
                            {
                                // A 429 waits Retry-After (or 60s) and retries this event; it never cancels the batch.
                                fetchedWithoutThrottle = await ThrottleRetry.RunAsync(
                                    () => RetryWithBackoffAsync(async () =>
                                    {
                                        MediaRequestPacer accountPacer = GetPacerForAccount(accountId);
                                        await accountPacer.WaitTurnAsync(rateLimitCts.Token);
                                        try
                                        {
                                            await session.GetDoorbotHistoryRecording(@event, fileName);
                                            // A successful media request ends this account's rate-limit incident.
                                            RecordMediaSuccess(accountId);
                                        }
                                        catch (ThrottledException ex)
                                        {
                                            // Each 429 pauses this account and slows it by a second; the rethrow keeps the existing retry handling.
                                            await RecordThrottledAsync(accountId, ex, rateLimitCts.Token);
                                            throw;
                                        }
                                    }, $"video for event {@event.Id}", rateLimitCts.Token),
                                    (wait, ct) =>
                                    {
                                        _lastRetryAfter = wait;
                                        _logger.LogWarning("Ring throttled video for event {EventId}; waiting {Seconds}s before retrying it", @event.Id, wait.TotalSeconds);
                                        return Task.Delay(wait, ct);
                                    },
                                    rateLimitCts.Token);
                            }
                            finally
                            {
                                _ = Interlocked.Decrement(ref _activeDownloads);
                            }

                            if (!fetchedWithoutThrottle)
                            {
                                // Still throttled after retries: not pulled in this run and not recorded as a permanent failure,
                                // so the next sync tries it again.
                                _ = Interlocked.Increment(ref throttledItems);
                                _logger.LogWarning("Ring kept throttling event {EventId}; it is not pulled this run", @event.Id);
                                _activityLog.Enqueue($"[yellow]⊘[/] {EscapeMarkup(Path.GetFileName(fileName))}: rate limited by Ring, will retry next sync");
                            }
                            else if (File.Exists(fileName))
                            {
                                long downloadedSize = new FileInfo(fileName).Length;
                                bool validated = downloadedSize > 0;
                                bool wroteMetadata = WriteMetadataFile(fileName, deviceId, @event, downloadedSize, "mp4", eventDbId);
                                if (wroteMetadata)
                                {
                                    _ = await _metadataTagger.TagEventIdAsync(fileName, eventDbId, rateLimitCts.Token);
                                }

                                // Compute SHA-256 hash for the downloaded file
                                string? sha256Hash = null;
                                if (validated)
                                {
                                    try
                                    {
                                        await using FileStream hashStream = File.OpenRead(fileName);
                                        byte[] hashBytes = await SHA256.HashDataAsync(hashStream, rateLimitCts.Token);
                                        sha256Hash = BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError("Failed to compute SHA-256 hash for {FileName}: {Message} ({ErrorType})", SanitizeForLog(fileName), ex.Message, ex.GetType().Name);
                                    }
                                }

                                // Record download event in database
                                if (sha256Hash != null)
                                {
                                    try
                                    {
                                        var downloadEvent = new DownloadEvent
                                        {
                                            Id = Guid.NewGuid(),
                                            DeviceId = deviceGuid,
                                            ProviderEventId = eventIdStr,
                                            EventType = @event.Kind,
                                            Answered = @event.Answered,
                                            Favorite = @event.Favorite,
                                            EventOccurredAtUtc = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime(),
                                            RecordingStatus = @event.Recording?.Status,
                                            DownloadStartedUtc = DateTime.UtcNow,
                                            DownloadCompletedUtc = DateTime.UtcNow,
                                            Success = true,
                                            AttemptCount = 1,
                                            AppVersion = typeof(RingMediaDownloadService).Assembly.GetName().Version?.ToString() ?? "unknown"
                                        };

                                        (string? Json, string Hash) = SerializeEventMetadata(@event);
                                        var mediaItem = new MediaItem
                                        {
                                            Id = Guid.NewGuid(),
                                            DeviceId = deviceGuid,
                                            DownloadEventId = downloadEvent.Id,
                                            FileName = Path.GetFileName(fileName),
                                            FilePath = await _mediaPaths.ToStoredAsync(fileName, cancellationToken),
                                            MediaFormat = "mp4",
                                            MediaKind = VideoForensics.Data.Common.Entities.MediaKinds.Clip,
                                            FileSizeBytes = downloadedSize,
                                            RecordedAtUtc = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime(),
                                            DownloadedAtUtc = DateTime.UtcNow,
                                            Sha256Hash = sha256Hash,
                                            IntegrityVerified = false,
                                            MetadataJson = Json,
                                            ApiSourceHash = Hash
                                        };

                                        // Extract structured CV metadata
                                        var mediaItemDetectionId = Guid.NewGuid();
                                        (MediaItemDetection? detection, List<DetectedPerson>? persons, List<DetectionTypeOccurrence>? occurrences) = RingCvMetadataExtractor.ExtractMetadata(@event, mediaItem.Id, mediaItemDetectionId);

                                        _ = await _dataClient.RecordDownloadEventAsync(
                                            downloadEvent,
                                            mediaItem,
                                            rateLimitCts.Token,
                                            detection,
                                            persons,
                                            occurrences);

                                        _ = await UpsertEventRecordAsync(deviceGuid, cameraName, eventIdStr, eventType, eventOccurredAtUtc,
                                            @event.SnapshotUrl, downloadedAtUtc: DateTime.UtcNow, hash: sha256Hash, rateLimitCts.Token, apiResponse: @event);

                                        // Update watermark after successful DownloadEvent recording using the authoritative EventOccurredAtUtc
                                        try
                                        {
                                            await _dataClient.UpdateDeviceWatermarkAsync(deviceGuid, downloadEvent.EventOccurredAtUtc, rateLimitCts.Token);
                                            _logger.LogDebug("Watermark advanced to {Timestamp} after recording {EventId}",
                                                downloadEvent.EventOccurredAtUtc, downloadEvent.ProviderEventId);
                                        }
                                        catch (Exception ex)
                                        {
                                            _logger.LogError("Failed to update watermark after recording event {EventId}: {Message} ({ErrorType})", downloadEvent.ProviderEventId, ex.Message, ex.GetType().Name);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError("Failed to record download event in database for {FileName}. Download succeeded but database record was not created.: {Message} ({ErrorType})", SanitizeForLog(fileName), ex.Message, ex.GetType().Name);
                                    }
                                }

                                lock (_statusLock)
                                {
                                    downloadedFiles++;
                                    downloadedBytes += downloadedSize;
                                    if (validated)
                                    {
                                        mediaFilesValidated++;
                                        validatedFiles.Add(fileName);
                                    }

                                    if (wroteMetadata)
                                    {
                                        metadataFilesWritten++;
                                    }

                                    RecordBytesForRate(downloadedSize);

                                    _currentStatus = _currentStatus with
                                    {
                                        FilesCompleted = downloadedFiles,
                                        BytesDownloaded = downloadedBytes,
                                        CurrentFile = fileName,
                                        ActiveConnections = Volatile.Read(ref _activeDownloads)
                                    };
                                }

                                _logger.LogInformation("Downloaded media file {FileName} ({Bytes} bytes) for event {EventId}", SanitizeForLog(Path.GetFileName(fileName)), downloadedSize, eventIdStr);
                                _activityLog.Enqueue($"[green]✓[/] {Path.GetFileName(fileName)} ({FormatBytes(downloadedSize)})");
                            }
                            else
                            {
                                _logger.LogWarning("Media file {FileName} is empty or invalid", SanitizeForLog(Path.GetFileName(fileName)));
                                _activityLog.Enqueue($"[red]✗[/] {Path.GetFileName(fileName)} empty/invalid");
                            }
                        }
                        catch (OperationCanceledException) when (rateLimitCts.Token.IsCancellationRequested)
                        {
                            _activityLog.Enqueue($"[yellow]⊘[/] {Path.GetFileName(fileName)} cancelled");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError("Failed to download video for event {EventId}: {Message} ({ErrorType})", @event.Id, ex.Message, ex.GetType().Name);
                            _activityLog.Enqueue($"[red]✗ {EscapeMarkup(Path.GetFileName(fileName))}: {EscapeMarkup(HumanizeExceptionTypeName(ex.GetType().Name))}[/]");
                            if (IsRateLimitError(ex))
                            {
                                _logger.LogInformation("Rate limit detected. Stopping remaining downloads for this device.");
                                rateLimited = true;
                                rateLimitCts.Cancel();
                            }
                            else
                            {
                                _ = Interlocked.Increment(ref otherItemFailures);

                                // Record the failed attempt so a subsequent run/"Continue downloading"
                                // can tell this item was already tried (see the MaxRetries skip check
                                // above) instead of hitting the Ring API again for something that will
                                // never succeed - e.g. DeviceUnknownException (HTTP 404), which means
                                // Ring itself no longer has this recording.
                                try
                                {
                                    var failedEvent = new DownloadEvent
                                    {
                                        Id = Guid.NewGuid(),
                                        DeviceId = deviceGuid,
                                        ProviderEventId = eventIdStr,
                                        EventType = @event.Kind,
                                        Answered = @event.Answered,
                                        Favorite = @event.Favorite,
                                        EventOccurredAtUtc = eventOccurredAtUtc,
                                        RecordingStatus = @event.Recording?.Status,
                                        DownloadStartedUtc = DateTime.UtcNow,
                                        DownloadCompletedUtc = DateTime.UtcNow,
                                        Success = false,
                                        AttemptCount = previousAttemptCount + 1,
                                        ErrorMessage = HumanizeExceptionTypeName(ex.GetType().Name) + ": " + ex.Message,
                                        AppVersion = typeof(RingMediaDownloadService).Assembly.GetName().Version?.ToString() ?? "unknown"
                                    };
                                    _ = await _dataClient.RecordDownloadEventAsync(failedEvent, media: null, CancellationToken.None);
                                }
                                catch (Exception recordEx)
                                {
                                    _logger.LogError("Failed to record failed-download attempt in database for event {EventId}: {Message} ({ErrorType})", eventIdStr, recordEx.Message, recordEx.GetType().Name);
                                }

                                // Persist the raw status code/body (when the exception carries one) against
                                // this event's stable Id - unlike the DownloadEvent above, which is upserted
                                // and only ever holds the latest attempt, every failed attempt gets its own
                                // row here so the full history survives retries.
                                try
                                {
                                    var apiErrorLog = new ProviderApiErrorLog
                                    {
                                        Id = Guid.NewGuid(),
                                        EventId = eventDbId == Guid.Empty ? null : eventDbId,
                                        DeviceId = deviceGuid,
                                        AttemptNumber = previousAttemptCount + 1,
                                        OccurredAtUtc = DateTime.UtcNow,
                                        HttpStatusCode = RingProviderApiErrorClassifier.GetHttpStatusCode(ex),
                                        ResponseBody = RingProviderApiErrorClassifier.GetResponseBody(ex),
                                        ExceptionType = ex.GetType().Name,
                                        ErrorMessage = ex.Message,
                                        ErrorCategory = RingProviderApiErrorClassifier.ClassifyProviderApiError(ex, existingRecord)
                                    };
                                    await _dataClient.RecordProviderApiErrorAsync(apiErrorLog, CancellationToken.None);
                                }
                                catch (Exception apiErrorRecordEx)
                                {
                                    _logger.LogError("Failed to record provider API error log for event {EventId}: {Message} ({ErrorType})", eventIdStr, apiErrorRecordEx.Message, apiErrorRecordEx.GetType().Name);
                                }
                            }
                        }
                        finally
                        {
                            if (acquiredSemaphore)
                            {
                                _ = concurrencySemaphore.Release();
                            }
                        }
                    });

                    await Task.WhenAll(downloadTasks);
                }
                catch (OperationCanceledException)
                {
                    // Either caller cancellation or an internal rate-limit-triggered stop — both
                    // mean "stop early", matching the previous sequential loop's plain `break`.
                    // Counts accumulated above still reflect whatever completed before the stop.
                }

                _currentStatus = _currentStatus with { IsDownloading = false };

                _logger.LogInformation("Downloaded {FileCount} videos ({Bytes} bytes) for device {DeviceName}",
                    downloadedFiles, downloadedBytes, deviceName);
                _logger.LogDebug("[DIAG] Peak concurrent downloads this batch: {Peak} (configured max: {Max}, items in batch: {ItemCount})",
                    _peakActiveDownloadsForBatch, _maxConcurrentFileDownloads, relevantEvents.Count);
                // _logger has no provider registered in Program.cs (nothing sinks LogInformation
                // anywhere right now), so also surface this via the activity log the UI already drains.
                _activityLog.Enqueue($"[grey][[DIAG]][/] Peak concurrent downloads: {_peakActiveDownloadsForBatch} (configured max: {_maxConcurrentFileDownloads}, items: {relevantEvents.Count})");

                // Update device watermark to batch end time to prevent re-scanning the last hour
                // on the next download (without this, the 1-hour watermark buffer causes regression).
                // Only update if we actually scanned events for this device.
                if (relevantEvents.Count > 0 && downloadedFiles > 0)
                {
                    try
                    {
                        await _dataClient.UpdateDeviceWatermarkAsync(deviceGuid, endDate, CancellationToken.None);
                        _logger.LogDebug("Advanced device watermark to batch end time {EndDate} to prevent re-scanning", endDate);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("Failed to update device watermark to batch end time; next download may re-process some events: {Message} ({ErrorType})", ex.Message, ex.GetType().Name);
                    }
                }

                // Permanently-skipped items (failed every retry, Ring never returns a valid recording
                // for them) are excluded from the matched count entirely - otherwise "N more matched
                // but weren't downloaded" can never reach zero and "Continue downloading" becomes a
                // dead-end loop that just re-shows the same unfixable items forever.
                int effectiveMatched = relevantEvents.Count - permanentlySkipped;

                string? skipReason = null;
                if (downloadedFiles < effectiveMatched)
                {
                    if (rateLimited)
                    {
                        skipReason = "rate limited by Ring API";
                    }
                    else if (cancellationToken.IsCancellationRequested)
                    {
                        skipReason = "cancelled";
                    }
                    else if (throttledItems > 0)
                    {
                        skipReason = throttledItems == 1 ? "1 item still rate limited by Ring" : $"{throttledItems} items still rate limited by Ring";
                    }
                    else if (otherItemFailures > 0)
                    {
                        skipReason = otherItemFailures == 1 ? "1 item failed to download" : $"{otherItemFailures} items failed to download";
                    }
                }

                if (permanentlySkipped > 0)
                {
                    string skippedNote = permanentlySkipped == 1
                        ? "1 item permanently unavailable (excluded)"
                        : $"{permanentlySkipped} items permanently unavailable (excluded)";
                    skipReason = skipReason == null ? skippedNote : $"{skipReason}; {skippedNote}";
                }

                return new DownloadResult(
                    Success: true,
                    FilesDownloaded: downloadedFiles,
                    BytesDownloaded: downloadedBytes,
                    MetadataFilesWritten: metadataFilesWritten,
                    MediaFilesValidated: mediaFilesValidated,
                    ValidatedFiles: validatedFiles,
                    FilesMatched: effectiveMatched,
                    SkipReason: skipReason,
                    FilesAlreadyPresent: alreadyPresentFiles,
                    RateLimited: rateLimited || throttledItems > 0,
                    RetryAfter: _lastRetryAfter
                );
            }
            catch (Exception ex)
            {
                if (ex is ThrottledException throttled)
                {
                    // A throttle is handled and expected: log the reason, not the stack.
                    _logger.LogWarning("Video download for device {DeviceName} skipped: {Reason}", deviceName, throttled.Message);
                }
                else
                {
                    _logger.LogError("Error downloading videos for device {DeviceName}: {Message} ({ErrorType})", deviceName, ex.Message, ex.GetType().Name);
                }

                _currentStatus = _currentStatus with { IsDownloading = false };
                return new DownloadResult(
                    Success: false,
                    ErrorMessage: $"Download failed: {ex.Message}"
                );
            }
        }

        /// <summary>
        /// Asks Ring to capture a fresh snapshot. Virtual so tests can simulate a refresh failure,
        /// because <see cref="Session.UpdateSnapshot"/> is not overridable and cannot be mocked.
        /// </summary>
        protected virtual Task RequestFreshSnapshotAsync(Session session, int doorbotId)
        {
            return session.UpdateSnapshot(doorbotId);
        }

        /// <summary>
        /// Downloads the single latest available snapshot for a device. Ring does not expose historical,
        /// per-event snapshots (DoorbotHistoryEvent.SnapshotUrl is always empty in practice) — the only
        /// snapshot API available is "the device's current/most-recent snapshot," optionally refreshed
        /// on demand. startDate/endDate are accepted for interface compatibility but have no effect here.
        /// </summary>
        public async Task<DownloadResult> DownloadSnapshotsAsync(string deviceId, string outputPath, DateTime startDate,
            DateTime endDate, string? providerLocationId = null, CancellationToken cancellationToken = default)
        {
            // Hoisted so the catch block below can attach a ProviderApiErrorLog to the right device
            // when the failure happens after device identity was resolved - null means it failed
            // before that point, in which case there's no device to correlate the error log against.
            Guid? resolvedDeviceGuid = null;
            try
            {
                _logger.LogDebug("Downloading latest snapshot for device {DeviceId}", deviceId);

                Session? session = _sessionProvider.GetSession(_cachedProviderAccountId ?? Guid.Empty);
                if (session == null)
                {
                    _logger.LogError("Not authenticated: Session is null");
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: "Download failed: not authenticated"
                    );
                }

                if (!int.TryParse(deviceId, out int doorbotId))
                {
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: $"Invalid device id: {deviceId}"
                    );
                }

                _ = Directory.CreateDirectory(outputPath);
                _currentStatus = _currentStatus with { IsDownloading = true, FilesTotal = 1, FilesCompleted = 0 };

                // Ask Ring to capture a fresh snapshot before fetching it. If that fails we stop here:
                // Ring's cached image would look current, and saving it gives a false sense of security.
                try
                {
                    await RequestFreshSnapshotAsync(session, doorbotId);
                    await Task.Delay(2000, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Could not trigger a fresh snapshot for device {DeviceId}; not saving the cached image: {Message} ({ErrorType})", deviceId, ex.Message, ex.GetType().Name);
                    _currentStatus = _currentStatus with { IsDownloading = false };
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: $"Could not capture a fresh snapshot for device {deviceId}: {ex.Message}"
                    );
                }

                // Snapshots carry no event data, so take the name from the device list (cached, so the
                // state/details lookups below reuse it). Falls back to deviceId if unavailable.
                string deviceNameForSnapshot = await ResolveDeviceNameAsync(session, deviceId, cancellationToken) ?? deviceId;
                // The name can repeat across cameras, so the log also carries the full device ID.
                _logger.LogInformation("Snapshot starting for {DeviceName} (ID {DeviceId})", deviceNameForSnapshot, deviceId);
                string fileName = Path.Combine(outputPath, MediaFileNamer.FormatMediaFileName(deviceNameForSnapshot, DateTime.UtcNow, "snapshot", "jpg"));

                await RetryWithBackoffAsync(async () =>
                {
                    await session.GetLatestSnapshot(doorbotId, fileName);
                }, $"latest snapshot for device {deviceId}", cancellationToken);

                if (!File.Exists(fileName))
                {
                    _currentStatus = _currentStatus with { IsDownloading = false };
                    _activityLog.Enqueue($"[red]✗[/] {deviceNameForSnapshot}: no snapshot available");
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: "No snapshot available for this device"
                    );
                }

                // Ring returns a tiny non-image error/placeholder body (observed: a fixed 10 bytes)
                // instead of an HTTP error when a device has no snapshot to give — e.g. an offline
                // stickup cam. Validate the JPEG magic number so we don't report a corrupt file as a
                // successful download.
                if (!IsValidJpeg(fileName))
                {
                    // Warn once while a device keeps returning non-images; repeats are debug until it returns a real image.
                    DateTime nowUtc = DateTime.UtcNow;
                    DateTime? lastWarnedUtc = _snapshotNonImageWarnedUtc.TryGetValue(deviceId, out DateTime last) ? last : null;
                    if (ShouldWarnNonImage(lastWarnedUtc, nowUtc, _snapshotWarningWindow))
                    {
                        _snapshotNonImageWarnedUtc[deviceId] = nowUtc;
                        _logger.LogWarning("{DeviceName} returned a non-image response instead of a snapshot (device likely offline)", deviceNameForSnapshot);
                    }
                    else
                    {
                        _logger.LogDebug("{DeviceName} still returns a non-image snapshot response", deviceNameForSnapshot);
                    }

                    File.Delete(fileName);
                    _currentStatus = _currentStatus with { IsDownloading = false };
                    _activityLog.Enqueue($"[red]✗[/] {deviceNameForSnapshot}: offline/no snapshot");
                    return new DownloadResult(
                        Success: false,
                        ErrorMessage: "No snapshot available for this device (device may be offline)"
                    );
                }

                _ = _snapshotNonImageWarnedUtc.TryRemove(deviceId, out _);
                long fileSize = new FileInfo(fileName).Length;
                var mediaItemId = Guid.NewGuid();
                bool metadataWritten = WriteSnapshotMetadataFile(fileName, deviceId, fileSize, mediaItemId);
                if (metadataWritten)
                {
                    _ = await _metadataTagger.TagEventIdAsync(fileName, mediaItemId, cancellationToken);
                }

                // Resolve device identity and record snapshot download
                (string? snapshotDeviceKind, bool? snapshotDeviceOnline) = await ResolveDeviceStateAsync(session, deviceId, cancellationToken);
                RingDeviceDetails? snapshotDeviceDetails = await ResolveDeviceDetailsAsync(session, deviceId, cancellationToken);
                Guid deviceGuid = await EnsureDeviceIdentityAsync(deviceId, deviceNameForSnapshot, providerLocationId, snapshotDeviceKind, snapshotDeviceOnline, cancellationToken, timeZoneId: snapshotDeviceDetails?.TimeZone, deviceFields: snapshotDeviceDetails?.DeviceFields);
                resolvedDeviceGuid = deviceGuid;

                // Compute SHA-256 hash for snapshot
                string sha256Hash = string.Empty;
                if (fileSize > 0)
                {
                    try
                    {
                        await using FileStream hashStream = File.OpenRead(fileName);
                        byte[] hashBytes = await SHA256.HashDataAsync(hashStream, cancellationToken);
                        sha256Hash = BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("Failed to compute SHA-256 hash for snapshot {FileName}: {Message} ({ErrorType})", SanitizeForLog(fileName), ex.Message, ex.GetType().Name);
                    }
                }

                // Record snapshot download in database
                // Record even when hashing failed: the file is on disk, and a missing row would hide the snapshot from Media and the loop.
                if (fileSize > 0)
                {
                    try
                    {
                        string snapshotEventId = $"snapshot-{DateTime.UtcNow:yyyyMMddHHmmss}";
                        var downloadEvent = new DownloadEvent
                        {
                            Id = Guid.NewGuid(),
                            DeviceId = deviceGuid,
                            ProviderEventId = snapshotEventId,
                            EventType = "snapshot",
                            Answered = false,
                            Favorite = false,
                            EventOccurredAtUtc = DateTime.UtcNow,
                            RecordingStatus = null,
                            DownloadStartedUtc = DateTime.UtcNow,
                            DownloadCompletedUtc = DateTime.UtcNow,
                            Success = true,
                            AttemptCount = 1,
                            AppVersion = typeof(RingMediaDownloadService).Assembly.GetName().Version?.ToString() ?? "unknown"
                        };

                        // eventId is the DownloadEvent's ProviderEventId, deviceId is MediaItem.DeviceId and the timestamp is RecordedAtUtc:
                        // only the app marker stays in the JSON.
                        (string Json, string Hash) = SerializeMetadata(new { type = "snapshot" });
                        var mediaItem = new MediaItem
                        {
                            Id = mediaItemId,
                            DeviceId = deviceGuid,
                            DownloadEventId = downloadEvent.Id,
                            FileName = Path.GetFileName(fileName),
                            FilePath = await _mediaPaths.ToStoredAsync(fileName, cancellationToken),
                            MediaFormat = "jpg",
                            MediaKind = VideoForensics.Data.Common.Entities.MediaKinds.Snapshot,
                            FileSizeBytes = fileSize,
                            RecordedAtUtc = DateTime.UtcNow,
                            DownloadedAtUtc = DateTime.UtcNow,
                            Sha256Hash = sha256Hash,
                            IntegrityVerified = false,
                            MetadataJson = Json,
                            ApiSourceHash = Hash
                        };

                        // Snapshots don't have CV properties, so no detection metadata to extract
                        _ = await _dataClient.RecordDownloadEventAsync(downloadEvent, mediaItem, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("Failed to record snapshot download event in database for {FileName}. Download succeeded but database record was not created.: {Message} ({ErrorType})", SanitizeForLog(fileName), ex.Message, ex.GetType().Name);
                    }
                }

                lock (_statusLock)
                {
                    RecordBytesForRate(fileSize);
                    _currentStatus = _currentStatus with
                    {
                        IsDownloading = false,
                        FilesCompleted = 1,
                        BytesDownloaded = fileSize,
                        CurrentFile = fileName
                    };
                }

                _activityLog.Enqueue($"[green]✓[/] {Path.GetFileName(fileName)} ({FormatBytes(fileSize)})");

                _logger.LogDebug("Downloaded latest snapshot ({Bytes} bytes) for device {DeviceId}", fileSize, deviceId);

                return new DownloadResult(
                    Success: true,
                    FilesDownloaded: 1,
                    BytesDownloaded: fileSize,
                    MetadataFilesWritten: metadataWritten ? 1 : 0,
                    MediaFilesValidated: fileSize > 0 ? 1 : 0,
                    ValidatedFiles: fileSize > 0 ? [fileName] : [],
                    FilesMatched: 1
                );
            }
            catch (Exception ex)
            {
                // The status is logged so a Ring refusal shows its cause here; the body stays in the provider API error log.
                string httpStatus = RingProviderApiErrorClassifier.GetHttpStatusCode(ex)?.ToString() ?? "none";
                // The exception is not passed to the logger: the message and type are enough, and a stack trace only adds noise.
                _logger.LogError("Error downloading snapshot for device {DeviceId} (HTTP {HttpStatus}): {ExceptionType}: {ErrorMessage}",
                    deviceId, httpStatus, ex.GetType().Name, ex.Message);
                _currentStatus = _currentStatus with { IsDownloading = false };

                if (resolvedDeviceGuid.HasValue)
                {
                    try
                    {
                        var apiErrorLog = new ProviderApiErrorLog
                        {
                            Id = Guid.NewGuid(),
                            EventId = null, // snapshots have no Event row
                            DeviceId = resolvedDeviceGuid.Value,
                            AttemptNumber = 1,
                            OccurredAtUtc = DateTime.UtcNow,
                            HttpStatusCode = RingProviderApiErrorClassifier.GetHttpStatusCode(ex),
                            ResponseBody = RingProviderApiErrorClassifier.GetResponseBody(ex),
                            ExceptionType = ex.GetType().Name,
                            ErrorMessage = ex.Message,
                            ErrorCategory = RingProviderApiErrorClassifier.ClassifyProviderApiError(ex, existingRecord: null)
                        };
                        await _dataClient.RecordProviderApiErrorAsync(apiErrorLog, CancellationToken.None);
                    }
                    catch (Exception apiErrorRecordEx)
                    {
                        _logger.LogError("Failed to record provider API error log for snapshot download, device {DeviceId}: {Message} ({ErrorType})", deviceId, apiErrorRecordEx.Message, apiErrorRecordEx.GetType().Name);
                    }
                }

                return new DownloadResult(
                    Success: false,
                    ErrorMessage: $"Download failed: {ex.Message}"
                );
            }
        }

        /// <summary>
        /// Upserts an Events-table record for a provider event, independent of download outcome.
        /// Called once per event at discovery (downloadedAtUtc/hash null) and again once the event
        /// is successfully downloaded and hashed, to progressively enrich the same row. Failures here
        /// are logged and swallowed — a bad Events write shouldn't fail the download itself.
        /// </summary>
        /// <summary>Serializes an API response object to JSON and computes its SHA256 hash for audit/change tracking.</summary>
        private (string Json, string Hash) SerializeMetadata(object? apiResponse)
        {
            if (apiResponse == null)
            {
                return (string.Empty, string.Empty);
            }

            string json = JsonSerializer.Serialize(apiResponse);
            return (json, RingEventPayloadRemainder.HashOf(json));
        }

        /// <summary>
        /// For a raw Ring event: the hash is over the full serialized payload (unchanged), but only the part with no structured
        /// home is returned for <c>MetadataJson</c> (null when nothing is left). The raw payload itself is not stored, so the
        /// hash cannot be re-verified from the database alone. App markers use <see cref="SerializeMetadata"/> and stay whole.
        /// </summary>
        private static (string? Json, string Hash) SerializeEventMetadata(object? apiResponse)
        {
            (string? remainder, string hash) = RingEventPayloadRemainder.Split(apiResponse);
            return (remainder, hash);
        }

        /// <summary>
        /// Resolves a doorbot history row to its string ding id. The doorbot id is exactly the ding id, so only one exact
        /// match on the device's own candidates counts. Zero or several equal candidates are left unlinked.
        /// </summary>
        /// <summary>What discovery recorded for one history event: whether it has a ding id, its ding id, and its Events row.</summary>
        private sealed record DiscoveryOutcome(bool Matched, string DingId, Guid EventDbId);

        /// <summary>
        /// Resolves each event's ding id, then writes every Events row in one transaction. Ding-id lookups stay outside the
        /// transaction because they can call Ring, and a held write gate must not wait on the network.
        /// </summary>
        private async Task<Dictionary<Entities.DoorbotHistoryEvent, DiscoveryOutcome>> RecordDiscoveriesAsync(
            IReadOnlyList<Entities.DoorbotHistoryEvent> events, string deviceId, Guid deviceGuid, CancellationToken ct)
        {
            var resolved = new List<(Entities.DoorbotHistoryEvent Event, DingIdMatchResult Link)>(events.Count);
            foreach (Entities.DoorbotHistoryEvent @event in events)
            {
                resolved.Add((@event, await ResolveDingIdAsync(@event, ct)));
            }

            var outcomes = new Dictionary<Entities.DoorbotHistoryEvent, DiscoveryOutcome>(ReferenceEqualityComparer.Instance);
            await _dataClient.RunInBatchAsync(async () =>
            {
                foreach ((Entities.DoorbotHistoryEvent @event, DingIdMatchResult dingLink) in resolved)
                {
                    string cameraName = @event.Doorbot?.Description ?? deviceId;
                    outcomes[@event] = await RecordDiscoveryAsync(@event, dingLink, cameraName, deviceGuid, ct);
                }
            }, ct);
            return outcomes;
        }

        private async Task<DiscoveryOutcome> RecordDiscoveryAsync(
            Entities.DoorbotHistoryEvent @event, DingIdMatchResult dingLink, string cameraName, Guid deviceGuid, CancellationToken ct)
        {
            string eventType = @event.Kind ?? "video";
            if (dingLink.Outcome != DingIdMatchOutcome.Matched)
            {
                // Why: the event exists at the provider but has no ding id yet, so it cannot be downloaded. Its row is stored now,
                // keyed by the doorbot id, so it is kept and can be linked to its ding once Ring assigns one.
                _logger.LogInformation("Stored unmatched doorbot event for {CameraName}: {Outcome}, awaiting its string ding id", SanitizeForLog(cameraName), dingLink.Outcome);
                if (@event.Id is { } doorbotHistoryId)
                {
                    DateTime unmatchedOccurredAtUtc = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime();
                    Guid unmatchedDbId = await UpsertEventRecordAsync(deviceGuid, cameraName, doorbotHistoryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        eventType, unmatchedOccurredAtUtc, @event.SnapshotUrl, downloadedAtUtc: null, hash: null, ct,
                        apiResponse: @event, awaitingDingId: true);
                    if (unmatchedDbId != Guid.Empty)
                    {
                        await LinkDoorbotEventAsync(@event, unmatchedDbId, ct);
                    }
                }

                return new DiscoveryOutcome(false, string.Empty, Guid.Empty);
            }

            string eventIdStr = dingLink.DingId!;
            DateTime eventOccurredAtUtc = (@event.CreatedAtDateTime ?? DateTime.UtcNow).ToUniversalTime();

            // Record this event in the Events table independent of download outcome —
            // Timeline/Integrity/Correlation/Audit forensic tools all read from Events,
            // not DownloadEvents, so an event must land here the moment it's discovered
            // (not only once/if it's successfully downloaded) or gaps and missing-download
            // detection have nothing to compare against.
            // Why: a row stored under the doorbot id before its ding id was known must be kept, not duplicated. Rekeying it to the
            // ding id lets the upsert below update that same row.
            if (@event.Id is { } matchedHistoryId
                && await _dataClient.GetLinkedEventAsync(matchedHistoryId.ToString(System.Globalization.CultureInfo.InvariantCulture), ct) is { } linkedRow
                && linkedRow.ProviderEventId != eventIdStr)
            {
                await _dataClient.RekeyLinkedEventAsync(linkedRow.Id, eventIdStr, ct);
            }

            // Why: on each sync every known event is seen again. When the stored row already holds this payload, the write
            // gate is left alone and the stored id stands in for the upsert's result.
            Event? unchanged = await UnchangedStoredEventAsync(deviceGuid, eventIdStr, sha256Hash: null, @event, ct);
            Guid eventDbId = unchanged?.Id ?? await UpsertEventRecordAsync(deviceGuid, cameraName, eventIdStr, eventType, eventOccurredAtUtc,
                @event.SnapshotUrl, downloadedAtUtc: null, hash: null, ct, apiResponse: @event);
            if (eventDbId != Guid.Empty)
            {
                await LinkDoorbotEventAsync(@event, eventDbId, ct);
            }

            return new DiscoveryOutcome(true, eventIdStr, eventDbId);
        }

        internal async Task<DingIdMatchResult> ResolveDingIdAsync(Entities.DoorbotHistoryEvent doorbotEvent, CancellationToken ct)
        {
            if (doorbotEvent.Id is not { } historyId || doorbotEvent.Doorbot is null)
            {
                return new DingIdMatchResult(DingIdMatchOutcome.Unmatched, null);
            }

            IReadOnlyList<string> candidates = await _dataClient.GetDingIdCandidatesAsync(doorbotEvent.Doorbot.Id, ct);
            return DingIdPrefixMatcher.Match(historyId.ToString(System.Globalization.CultureInfo.InvariantCulture), candidates);
        }

        /// <summary>Stores the Events link on the doorbot history row. A failed link is logged and does not stop the download.</summary>
        private async Task LinkDoorbotEventAsync(Entities.DoorbotHistoryEvent doorbotEvent, Guid eventDbId, CancellationToken ct)
        {
            try
            {
                await _dataClient.LinkDoorbotHistoryEventAsync(doorbotEvent.Id!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), eventDbId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to link doorbot event to its Events row ({ExceptionType}): {Message}", ex.GetType().Name, ex.Message);
            }
        }

        /// <summary>
        /// Returns the stored Events row when it already holds this API payload (and, for a downloaded file, the same file hash),
        /// so the caller can skip the re-upsert. Returns null when the row is missing or any stored value differs.
        /// </summary>
        /// <remarks>
        /// Why: the upsert runs through the single write gate, and a sync re-upserts every known event. Comparing the stored
        /// hashes first keeps those re-upserts off the gate when nothing changed. The download-status fields are kept by the
        /// upsert anyway, so a discovery-only check compares just the payload hash.
        /// </remarks>
        private async Task<Event?> UnchangedStoredEventAsync(Guid deviceGuid, string providerEventId, string? sha256Hash, object apiResponse, CancellationToken ct)
        {
            Event? stored = await _dataClient.GetEventAsync(deviceGuid, providerEventId, ct);
            if (stored is null)
            {
                return null;
            }

            string apiHash = SerializeEventMetadata(apiResponse).Hash;
            if (!string.Equals(stored.ApiSourceHash, apiHash, StringComparison.Ordinal))
            {
                return null;
            }

            if (sha256Hash is not null
                && (stored.DownloadedAtUtc is null || !string.Equals(stored.EventIntegrityHash, sha256Hash, StringComparison.Ordinal)))
            {
                return null;
            }

            return stored;
        }

        private async Task<Guid> UpsertEventRecordAsync(Guid deviceGuid, string deviceName, string providerEventId, string eventType,
            DateTime occurredAtUtc, string? snapshotUrl, DateTime? downloadedAtUtc, string? hash, CancellationToken ct,
            object? apiResponse = null, bool awaitingDingId = false)
        {
            try
            {
                (string? Json, string Hash) = SerializeEventMetadata(apiResponse);
                var evt = new Event
                {
                    Id = Guid.NewGuid(),
                    DeviceId = deviceGuid,
                    ProviderEventId = providerEventId,
                    EventType = eventType,
                    OccurredAtUtc = occurredAtUtc,
                    SnapshotUrl = snapshotUrl,
                    DiscoveredAtUtc = DateTime.UtcNow,
                    DownloadedAtUtc = downloadedAtUtc,
                    EventIntegrityHash = hash,
                    MetadataJson = Json,
                    ApiSourceHash = Hash,
                    RecordingStatus = (apiResponse as Entities.DoorbotHistoryEvent)?.Recording?.Status,
                    AwaitingDingId = awaitingDingId,
                };

                // Extract detection metadata if the API response is a DoorbotHistoryEvent
                EventDetection? detection = null;
                List<EventDetectionZone>? zones = null;
                List<EventSecurityAlert>? alerts = null;
                List<EventDetectedPerson>? persons = null;
                List<EventDetectionTypeOccurrence>? occurrences = null;

                if (apiResponse is Entities.DoorbotHistoryEvent doorbotEvent)
                {
                    (detection, zones, alerts, persons, occurrences) = RingCvMetadataExtractor.ExtractEventMetadata(doorbotEvent, evt.Id);
                }

                Event upserted = await _dataClient.UpsertEventAsync(evt, ct, detection, zones, alerts, persons, occurrences);
                return upserted.Id;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return Guid.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to upsert Events record for event {ProviderEventId}: {Message} ({ErrorType})", providerEventId, ex.Message, ex.GetType().Name);
                return Guid.Empty;
            }
        }

        /// <summary>How many events already on disk may re-record themselves at the same time.</summary>
        private const int MaxConcurrentExistingEventUpserts = 2;

        public DownloadStatus GetStatus()
        {
            lock (_statusLock)
            {
                return _currentStatus;
            }
        }

        // Track bytes for 5-second rolling average transfer rate
        private void RecordBytesForRate(long bytes)
        {
            lock (_statusLock)
            {
                DateTime now = DateTime.UtcNow;
                double elapsedSeconds = (now - _rateWindowStart).TotalSeconds;

                // Reset window if it's been 5+ seconds
                if (elapsedSeconds >= 5.0)
                {
                    _rateWindowStart = now;
                    _rateWindowBytes = bytes;
                }
                else
                {
                    _rateWindowBytes += bytes;
                }

                // Calculate current rate in MB/s
                double rateMbps = elapsedSeconds > 0 ? _rateWindowBytes / (1024.0 * 1024.0) / elapsedSeconds : 0.0;
                _currentStatus = _currentStatus with { CurrentSpeedMbps = rateMbps };
            }
        }

        public IReadOnlyList<string> DrainActivityLog()
        {
            var items = new List<string>();
            while (_activityLog.TryDequeue(out string? item))
            {
                items.Add(item);
            }

            return items;
        }

        private static string FormatBytes(long bytes)
        {
            const double kb = 1024;
            const double mb = kb * 1024;
            return bytes >= mb ? $"{bytes / mb:F1} MB" : bytes >= kb ? $"{bytes / kb:F1} KB" : $"{bytes} bytes";
        }

        private static string EscapeMarkup(string? text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace("[", "[[").Replace("]", "]]");
        }

        /// <summary>Turns a PascalCase exception type name (e.g. "DeviceUnknownException") into a
        /// readable, space-separated form ("Device Unknown Exception") for display in the activity log.</summary>
        private static string HumanizeExceptionTypeName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return typeName;
            }

            var sb = new System.Text.StringBuilder(typeName.Length + 8);
            for (int i = 0; i < typeName.Length; i++)
            {
                if (i > 0 && char.IsUpper(typeName[i]) && !char.IsUpper(typeName[i - 1]))
                {
                    _ = sb.Append(' ');
                }

                _ = sb.Append(typeName[i]);
            }

            return sb.ToString();
        }

        /// <summary>Every CV detection type Ring reported for the event: the overall type and each individual detection.</summary>
        private static IEnumerable<string?> CvDetectionTypes(Entities.DoorbotHistoryEvent @event)
        {
            Entities.CvProperties? cv = @event.CvProperties;
            if (cv is null)
            {
                yield break;
            }

            yield return cv.DetectionType;
            if (cv.DetectionTypes is null)
            {
                yield break;
            }

            foreach (Entities.CvDetectionType detection in cv.DetectionTypes)
            {
                yield return detection?.DetectionType;
            }
        }

        private bool WriteMetadataFile(string mediaFilePath, string deviceId, Entities.DoorbotHistoryEvent @event, long fileSizeBytes, string mediaFormat, Guid eventDbId)
        {
            try
            {
                Entities.CvProperties cv = @event.CvProperties;
                var metadata = new RingEventMetadata(
                    FileName: Path.GetFileName(mediaFilePath),
                    DeviceId: deviceId,
                    DeviceName: @event.Doorbot?.Description ?? deviceId,
                    EventId: @event.Id?.ToString() ?? "unknown",
                    EventDbId: eventDbId,
                    EventType: @event.Kind,
                    Answered: @event.Answered,
                    Favorite: @event.Favorite,
                    RecordedAt: @event.CreatedAtDateTime ?? DateTime.MinValue,
                    FileSizeBytes: fileSizeBytes,
                    MediaFormat: mediaFormat,
                    RecordingStatus: @event.Recording?.Status,
                    SnapshotUrl: @event.SnapshotUrl,
                    LocationId: @event.Doorbot?.LocationId,
                    ComputerVision: cv == null ? null : new RingCvMetadata(
                        PersonDetected: cv.PersonDetected,
                        StreamBroken: cv.StreamBroken,
                        DetectionType: cv.DetectionType,
                        Detections: cv.DetectionTypes?
                            .Select(d => new RingCvDetection(d.DetectionType, d.VerifiedTimestamps))
                            .ToList(),
                        FullDescription: cv.FullDescription,
                        ShortDescription: cv.ShortDescription,
                        Similarity: cv.Similarity,
                        Anomaly: cv.Anomaly,
                        Tags: cv.Tags,
                        SecurityAlerts: cv.SecurityAlerts == null ? null :
                            new RingSecurityAlerts(cv.SecurityAlerts.Severity, cv.SecurityAlerts.Alerts),
                        Profiles: cv.Profiles?
                            .Select(p => new RingCvProfile(p.Id, p.Name, p.Confidence))
                            .ToList(),
                        Zones: cv.DetectionDetails?.Zones?
                            .Select(z => new RingCvZone(z.Id, z.Name, z.Confidence))
                            .ToList(),
                        DetectionConfidence: cv.DetectionDetails?.Confidence,
                        ModelVersion: cv.DetectionDetails?.ModelVersion
                    )
                );

                string metadataPath = Path.ChangeExtension(mediaFilePath, ".json");
                string json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
                File.WriteAllText(metadataPath, json);

                if (!ValidateJsonSidecar(metadataPath, "event metadata"))
                {
                    _logger.LogError("Validation failed for metadata sidecar {MetadataPath}", SanitizeForLog(metadataPath));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to write metadata file for {MediaFilePath}: {Message} ({ErrorType})", SanitizeForLog(mediaFilePath), ex.Message, ex.GetType().Name);
                return false;
            }
        }

        private record RingEventMetadata(
            string FileName,
            string DeviceId,
            string DeviceName,
            string EventId,
            Guid EventDbId,
            string? EventType,
            bool Answered,
            bool Favorite,
            DateTime RecordedAt,
            long FileSizeBytes,
            string MediaFormat,
            string? RecordingStatus,
            string? SnapshotUrl,
            Guid? LocationId,
            RingCvMetadata? ComputerVision
        );

        /// <summary>Ring AI computer-vision analysis for an event, when available (not all events are CV-evaluated).</summary>
        private record RingCvMetadata(
            bool? PersonDetected,
            bool? StreamBroken,
            string? DetectionType,
            List<RingCvDetection>? Detections,
            string? FullDescription,
            string? ShortDescription,
            double? Similarity,
            double? Anomaly,
            List<string>? Tags,
            RingSecurityAlerts? SecurityAlerts,
            List<RingCvProfile>? Profiles,
            List<RingCvZone>? Zones,
            double? DetectionConfidence,
            string? ModelVersion
        );

        private record RingCvDetection(string? Type, List<long>? VerifiedTimestampsEpochMs);
        private record RingSecurityAlerts(string? Severity, List<string>? Alerts);
        private record RingCvProfile(string? Id, string? Name, double? Confidence);
        private record RingCvZone(string? Id, string? Name, double? Confidence);

        /// <inheritdoc />
        public static bool ShouldWarnNonImage(DateTime? lastWarnedUtc, DateTime nowUtc, TimeSpan window)
        {
            return lastWarnedUtc is null || nowUtc - lastWarnedUtc.Value >= window;
        }

        /// <inheritdoc />
        public void SetSnapshotWarningWindow(TimeSpan window)
        {
            _snapshotWarningWindow = window > TimeSpan.Zero ? window : TimeSpan.FromMinutes(15);
        }

        public void SetActiveProviderAccountId(Guid accountId)
        {
            _cachedProviderAccountId = accountId;
        }

        /// <summary>
        /// Looks up a device's display name (Description) from the cached device list. Returns null when the
        /// list can't be fetched or the device isn't in it, so callers can fall back to the provider id.
        /// </summary>
        internal async Task<string?> ResolveDeviceNameAsync(Session session, string providerDeviceId, CancellationToken ct)
        {
            try
            {
                Entities.Devices? devices = await GetDevicesForHealthAsync(session, ct);
                return FindDeviceName(devices, providerDeviceId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "Could not fetch device list to resolve the name of device {DeviceId}", providerDeviceId);
                return null;
            }
        }

        private static string? FindDeviceName(Entities.Devices? devices, string providerDeviceId)
        {
            return devices == null
                ? null
                : devices.Doorbots?.FirstOrDefault(d => d.Id.ToString() == providerDeviceId)?.Description
                ?? devices.StickupCams?.FirstOrDefault(d => d.Id.HasValue && d.Id.Value.ToString() == providerDeviceId)?.Description
                ?? devices.AuthorizedDoorbots?.FirstOrDefault(d => d.Id.ToString() == providerDeviceId)?.Description
                ?? devices.Chimes?.FirstOrDefault(c => c.Id.ToString() == providerDeviceId)?.Description;
        }

        /// <summary>
        /// Looks up a device's real kind and online state from the device list (the same source discovery
        /// uses). Returns (null, null) when the list can't be fetched, so the device is recorded as Unknown
        /// with an unknown online state rather than the download failing.
        /// </summary>
        internal async Task<(string? Kind, bool? IsOnline)> ResolveDeviceStateAsync(Session session, string providerDeviceId, CancellationToken ct)
        {
            Entities.Devices? devices;
            try
            {
                devices = await GetDevicesForHealthAsync(session, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError("Could not fetch device list to resolve device {DeviceId}; recording it as Unknown with unknown online state: {Message} ({ErrorType})", providerDeviceId, ex.Message, ex.GetType().Name);
                return (null, null);
            }

            return ResolveDeviceState(devices, providerDeviceId);
        }

        /// <summary>
        /// Finds the device in the list and returns its raw kind plus online state. Online follows discovery's
        /// rule: Health.Connected first, then Subscribed (doorbots and stickup cams). Chimes have no Subscribed
        /// field, so they use Health only. Returns null online when none of those is present, so an unknown
        /// state is never stored as offline.
        /// </summary>
        internal static (string? Kind, bool? IsOnline) ResolveDeviceState(Entities.Devices? devices, string providerDeviceId)
        {
            if (devices == null)
            {
                return (null, null);
            }

            Entities.Doorbot? doorbot = devices.Doorbots?.FirstOrDefault(d => d.Id.ToString() == providerDeviceId);
            if (doorbot != null)
            {
                return (KindOrListType(doorbot.Kind, "doorbot"), doorbot.Health?.Connected ?? doorbot.Subscribed);
            }

            Entities.StickupCam? stickupCam = devices.StickupCams?.FirstOrDefault(d => d.Id.HasValue && d.Id.Value.ToString() == providerDeviceId);
            if (stickupCam != null)
            {
                return (KindOrListType(stickupCam.Kind, "stickup_cam"), stickupCam.Health?.Connected ?? stickupCam.Subscribed);
            }

            Entities.Doorbot? authorizedDoorbot = devices.AuthorizedDoorbots?.FirstOrDefault(d => d.Id.ToString() == providerDeviceId);
            if (authorizedDoorbot != null)
            {
                return (KindOrListType(authorizedDoorbot.Kind, "authorized_doorbot"), authorizedDoorbot.Health?.Connected ?? authorizedDoorbot.Subscribed);
            }

            Entities.Chime? chime = devices.Chimes?.FirstOrDefault(c => c.Id.ToString() == providerDeviceId);
            if (chime != null)
            {
                return (KindOrListType(chime.Kind, "chime"), chime.Health?.Connected);
            }

            return (null, null);
        }

        // Discovery's device Metadata["kind"] is the raw Ring kind; when Ring omits it, discovery's Type
        // (the list the device came from) is the fallback, which is the same thing the sync path does.
        private static string KindOrListType(string? kind, string listType)
        {
            return string.IsNullOrWhiteSpace(kind) ? listType : kind;
        }

        internal async Task<Guid> EnsureDeviceIdentityAsync(string providerDeviceId, string deviceName, string? providerLocationId, string? providerDeviceKind, bool? isOnline, CancellationToken ct, string? timeZoneId = null, DeviceDetailFields? deviceFields = null)
        {
            // Check per-device cache first
            if (_deviceIdCache.TryGetValue(providerDeviceId, out Guid cachedDeviceId))
            {
                return cachedDeviceId;
            }

            // Why: the inventory sync already stored this device under its real location. Linking to that row keeps events
            // off the placeholder location below, which is only for a device the sync has not seen.
            if (_referenceCache is not null && _cachedProviderAccountId is { } accountId &&
                _referenceCache.FindDevice(accountId, providerDeviceId) is { } known)
            {
                _ = _deviceIdCache.TryAdd(providerDeviceId, known.Id);
                return known.Id;
            }

            // Falls back to a synthetic "default" location only when the caller genuinely has no
            // real Ring location id for this device. The sync path uses the same fallback, so
            // both agree on the placeholder's identity instead of creating two different
            // "default" locations.
            string effectiveLocationId = string.IsNullOrEmpty(providerLocationId) ? "default" : providerLocationId;

            // Resolve Account/Location once per effectiveLocationId and cache them
            await _identityResolutionLock.WaitAsync(ct);
            Guid locationGuid;
            try
            {
                if (_deviceIdCache.TryGetValue(providerDeviceId, out cachedDeviceId))
                {
                    return cachedDeviceId;
                }

                if (!_cachedProviderAccountId.HasValue)
                {
                    // SetActiveProviderAccountId wasn't called before this - shouldn't normally
                    // happen since the caller resolves the real active account first, but fall back
                    // to a synthetic placeholder rather than failing the whole download outright.
                    _logger.LogWarning("No active provider account set; falling back to a synthetic placeholder account for device identity resolution");
                    (_, ProviderAccount? account) = await _dataClient.EnsureUserAndAccountAsync(
                        "Ring",
                        "default",
                        "default",
                        null,
                        ct);
                    _cachedProviderAccountId = account.Id;
                }

                if (!_locationIdCache.TryGetValue(effectiveLocationId, out locationGuid))
                {
                    Data.Common.Entities.Location location = await _dataClient.EnsureLocationAsync(
                        _cachedProviderAccountId.Value,
                        effectiveLocationId,
                        effectiveLocationId,
                        null,
                        ct: ct);
                    locationGuid = location.Id;
                    _locationIdCache[effectiveLocationId] = locationGuid;
                }
            }
            finally
            {
                _ = _identityResolutionLock.Release();
            }

            // Now resolve the device
            Data.Common.Entities.Device device = await _dataClient.EnsureDeviceAsync(
                locationGuid,
                providerDeviceId,
                deviceName,
                RingDeviceTypeMapper.MapDeviceType(providerDeviceKind),
                isOnline,
                ct: ct,
                timeZoneId: timeZoneId,
                details: deviceFields);

            // Cache in the per-device dictionary
            _ = _deviceIdCache.TryAdd(providerDeviceId, device.Id);
            return device.Id;
        }

        /// <summary>
        /// Fetches this device's current battery/connectivity telemetry and its device details (capabilities,
        /// features, alerts) and persists them, so gap-analysis can later explain a recording gap with real data
        /// ("battery was at 8% shortly before this gap began") instead of guessing. Best-effort:
        /// any failure here is logged and swallowed, never fails the underlying video download.
        /// </summary>
        internal async Task CaptureDeviceHealthSnapshotAsync(Session session, string providerDeviceId, string deviceName, Guid deviceGuid, CancellationToken ct)
        {
            try
            {
                Entities.Devices? devices = await GetDevicesForHealthAsync(session, ct);

                Guid? healthId = null;
                Entities.DeviceHealth? health = DeviceHealthMatcher.FindDeviceHealth(devices, providerDeviceId);
                if (health == null)
                {
                    _logger.LogDebug("No health telemetry available for device {DeviceName} in this run", deviceName);
                }
                else
                {
                    Data.Common.Entities.DeviceHealth deviceHealth = BuildDeviceHealth(health, deviceGuid, DateTime.UtcNow);
                    _ = await _dataClient.RecordDeviceHealthAsync(deviceHealth, ct);
                    healthId = deviceHealth.Id;
                    _logger.LogDebug("Captured health metric for device {DeviceName}: battery={Battery}%, online={IsOnline}, rssi={Rssi}",
                        deviceName, deviceHealth.BatteryPercentage, deviceHealth.IsOnline, deviceHealth.WifiSignalRssi);
                }

                RingDeviceDetails? details = RingDeviceDetailsMapper.Find(devices, providerDeviceId);
                if (details == null)
                {
                    _logger.LogDebug("No device details available for device {DeviceName} in this run", deviceName);
                    return;
                }

                RingUnstoredValueLog.Log(_logger, deviceName, details);
                DateTime nowUtc = DateTime.UtcNow;
                // The download path can see a new kind before the settings sync does, so it records unknown kinds too.
                await RingModelDiscovery.RecordUnknownKindAsync(
                    _dataClient, details.DeviceFields?.RingKind, RingModelDiscovery.FamilyFor(devices, providerDeviceId), ct);
                // Official spec first. Without one, the largest video resolution this device has produced stands in for it.
                string? resolution = ModelCatalog.Find(details.DeviceFields?.RingKind)?.Resolution
                    ?? VideoForensics.Providers.Ring.Catalog.ResolutionPicker.LargestByPixels(await _dataClient.GetObservedVideoResolutionsAsync(deviceGuid, ct));
                await _dataClient.RecordDeviceDetailsAsync(
                    deviceGuid,
                    healthId,
                    RingDeviceDetailsMapper.ToCapabilities(details, deviceGuid, nowUtc, resolution),
                    RingDeviceDetailsMapper.ToFeatures(details, deviceGuid),
                    RingDeviceDetailsMapper.ToAlerts(details, deviceGuid),
                    ct,
                    RingDeviceDetailsMapper.ToDeviceListSettingsChildren(details, deviceGuid));
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Failed to capture device health or details for device {DeviceName} (non-critical): {Message} ({ErrorType})", deviceName, ex.Message, ex.GetType().Name);
            }
        }

        /// <summary>Maps Ring's health telemetry onto a DeviceHealths row for the given device.</summary>
        internal static Data.Common.Entities.DeviceHealth BuildDeviceHealth(Entities.DeviceHealth health, Guid deviceGuid, DateTime capturedAtUtc)
        {
            return RingHealthTelemetryMapper.BuildDeviceHealth(health, deviceGuid, capturedAtUtc);
        }

        /// <summary>Returns the device's details from the cached ring_devices response, or null when they cannot be read.</summary>
        internal async Task<RingDeviceDetails?> ResolveDeviceDetailsAsync(Session session, string providerDeviceId, CancellationToken ct)
        {
            try
            {
                Entities.Devices? devices = await GetDevicesForHealthAsync(session, ct);
                return RingDeviceDetailsMapper.Find(devices, providerDeviceId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError("Could not fetch device list to resolve details for device {DeviceId}; continuing without them: {Message} ({ErrorType})", providerDeviceId, ex.Message, ex.GetType().Name);
                return null;
            }
        }

        private async Task<Entities.Devices?> GetDevicesForHealthAsync(Session session, CancellationToken ct)
        {
            if (_cachedHealthDevices != null && DateTime.UtcNow - _cachedHealthDevicesAt < HealthCacheTtl)
            {
                return _cachedHealthDevices;
            }

            await _healthCacheLock.WaitAsync(ct);
            try
            {
                if (_cachedHealthDevices != null && DateTime.UtcNow - _cachedHealthDevicesAt < HealthCacheTtl)
                {
                    return _cachedHealthDevices;
                }

                Entities.Devices devices = await session.GetRingDevices();
                _cachedHealthDevices = devices;
                _cachedHealthDevicesAt = DateTime.UtcNow;
                return devices;
            }
            finally
            {
                _ = _healthCacheLock.Release();
            }
        }

        // GetDoorbotsHistory already fetches every device's events in one paginated sweep (no
        // doorbotId means "all doorbots"). The remaining inefficiency was that each device carries
        // its own watermark-derived start date, and the old exact-match cache treated any different
        // start date as a total miss - so 11 devices with 11 different watermarks meant 11 separate
        // full paginated walks of account history, each one a fresh chance to trip Ring's rate limit.
        //
        // A request whose [startDate, endDate] falls entirely inside what's already cached is now
        // served by filtering the cached events in memory - no network call at all. A request that
        // needs data older than what's cached (a device with an earlier watermark) fetches the union
        // of the two ranges once and widens the cache, rather than narrowing back down - so as long
        // as devices are processed widest-range-first (see the sync path's device loop), the whole
        // batch costs exactly one real history fetch.
        private async Task<List<Entities.DoorbotHistoryEvent>> GetHistoryEventsAsync(Session session, DateTime startDate, DateTime endDate)
        {
            await _historyCacheLock.WaitAsync();
            try
            {
                if (_cachedHistoryEvents != null && _cachedHistoryStart.HasValue && _cachedHistoryEnd.HasValue &&
                    startDate >= _cachedHistoryStart.Value && endDate <= _cachedHistoryEnd.Value)
                {
                    if (startDate == _cachedHistoryStart.Value && endDate == _cachedHistoryEnd.Value)
                    {
                        _logger.LogDebug("Reusing cached doorbot history for {StartDate} to {EndDate} ({Count} events)",
                            startDate, endDate, _cachedHistoryEvents.Count);
                        return _cachedHistoryEvents;
                    }

                    var filtered = _cachedHistoryEvents
                        .Where(e => e.CreatedAtDateTime.HasValue && e.CreatedAtDateTime.Value >= startDate && e.CreatedAtDateTime.Value <= endDate)
                        .ToList();
                    _logger.LogDebug("Serving {StartDate} to {EndDate} ({Count} events) from the wider cached range {CachedStart} to {CachedEnd} - no fetch needed",
                        startDate, endDate, filtered.Count, _cachedHistoryStart, _cachedHistoryEnd);
                    return filtered;
                }

                DateTime fetchStart = _cachedHistoryStart.HasValue && _cachedHistoryStart.Value < startDate ? _cachedHistoryStart.Value : startDate;
                DateTime fetchEnd = _cachedHistoryEnd.HasValue && _cachedHistoryEnd.Value > endDate ? _cachedHistoryEnd.Value : endDate;

                _logger.LogDebug("Fetching doorbot history for {StartDate} to {EndDate}", fetchStart, fetchEnd);
                List<Entities.DoorbotHistoryEvent> events = await session.GetDoorbotsHistory(fetchStart, fetchEnd);
                _cachedHistoryEvents = events ?? [];
                _cachedHistoryStart = fetchStart;
                _cachedHistoryEnd = fetchEnd;

                // The fetch above may have covered a wider union range than this specific caller
                // asked for (to satisfy the cache widening above) - callers don't re-filter by date
                // themselves, so return only the slice matching what was actually requested.
                return fetchStart == startDate && fetchEnd == endDate
                    ? _cachedHistoryEvents
                    : _cachedHistoryEvents
                    .Where(e => e.CreatedAtDateTime.HasValue && e.CreatedAtDateTime.Value >= startDate && e.CreatedAtDateTime.Value <= endDate)
                    .ToList();
            }
            finally
            {
                _ = _historyCacheLock.Release();
            }
        }

        private static bool IsValidJpeg(string filePath)
        {
            try
            {
                using FileStream stream = File.OpenRead(filePath);
                if (stream.Length < 4)
                {
                    return false;
                }

                Span<byte> header = stackalloc byte[3];
                int read = stream.Read(header);
                // JPEG files start with the SOI marker: FF D8 FF
                return read == 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }
            catch
            {
                return false;
            }
        }

        private bool WriteSnapshotMetadataFile(string mediaFilePath, string deviceId, long fileSizeBytes, Guid mediaItemId)
        {
            try
            {
                var metadata = new RingSnapshotMetadata(
                    FileName: Path.GetFileName(mediaFilePath),
                    DeviceId: deviceId,
                    MediaItemId: mediaItemId,
                    CapturedAt: DateTime.Now,
                    FileSizeBytes: fileSizeBytes,
                    MediaFormat: "jpg"
                );

                string metadataPath = Path.ChangeExtension(mediaFilePath, ".json");
                string json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(metadataPath, json);

                if (!ValidateJsonSidecar(metadataPath, "snapshot metadata"))
                {
                    _logger.LogError("Validation failed for metadata sidecar {MetadataPath}", SanitizeForLog(metadataPath));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to write metadata file for {MediaFilePath}: {Message} ({ErrorType})", SanitizeForLog(mediaFilePath), ex.Message, ex.GetType().Name);
                return false;
            }
        }

        /// <summary>
        /// Metadata for a device's latest-snapshot download. Unlike video metadata, this isn't tied
        /// to a specific historical event — CapturedAt reflects when we fetched it, not necessarily
        /// when Ring's camera captured the underlying image (Ring doesn't expose that timestamp here).
        /// </summary>
        private record RingSnapshotMetadata(
            string FileName,
            string DeviceId,
            Guid MediaItemId,
            DateTime CapturedAt,
            long FileSizeBytes,
            string MediaFormat
        );

        private async Task RetryWithBackoffAsync(Func<Task> operation, string operationName, CancellationToken cancellationToken)
        {
            int delayMs = InitialDelayMs;

            for (int attempt = 1; attempt <= MaxRetries; attempt++)
            {
                try
                {
                    await operation();
                    return;
                }
                // A hard ban (see Session.GetRateLimitBanUntilUtc) fails every attempt identically
                // with no network call - retrying here just re-runs this backoff loop for zero chance
                // of success, so let it propagate immediately instead of grinding through it.
                catch (Exception ex) when (IsRateLimitError(ex) && attempt < MaxRetries && (ex as VideoForensics.Providers.Ring.Exceptions.ThrottledException)?.IsHardBan != true)
                {
                    _logger.LogWarning("Rate limit on {Operation} (attempt {Attempt}/{Max}). Waiting {DelayMs}ms before retry.",
                        operationName, attempt, MaxRetries, delayMs);

                    await Task.Delay(delayMs, cancellationToken);
                    delayMs = Math.Min(delayMs * 2, MaxDelayMs);
                }
            }

            // Final attempt without catch
            await operation();
        }

        private bool IsRateLimitError(Exception ex)
        {
            string message = ex.Message ?? string.Empty;

            return message.Contains("too many requests", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("rate limit", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("429", StringComparison.OrdinalIgnoreCase) ||
                   message.Contains("denied by Ring", StringComparison.OrdinalIgnoreCase);
        }

        private bool ValidateJsonSidecar(string jsonPath, string metadataType)
        {
            try
            {
                // File exists and is readable
                if (!File.Exists(jsonPath))
                {
                    _logger.LogWarning("JSON sidecar file does not exist: {JsonPath}", SanitizeForLog(jsonPath));
                    return false;
                }

                var fileInfo = new FileInfo(jsonPath);

                // File is not empty (minimum valid JSON is {})
                if (fileInfo.Length < 2)
                {
                    _logger.LogWarning("JSON sidecar file is too small ({Size} bytes): {JsonPath}", fileInfo.Length, SanitizeForLog(jsonPath));
                    return false;
                }

                // JSON is valid
                string content = File.ReadAllText(jsonPath);
                using var doc = JsonDocument.Parse(content);
                // If we can parse it and get the root element, it's valid JSON
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    _logger.LogDebug("✓ Validated {MetadataType} sidecar: {JsonPath} ({Size} bytes)",
                        SanitizeForLog(metadataType), Path.GetFileName(SanitizeForLog(jsonPath)), fileInfo.Length);
                    return true;
                }
                else
                {
                    _logger.LogWarning("JSON sidecar root is not an object: {JsonPath}", SanitizeForLog(jsonPath));
                    return false;
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError("Invalid JSON in sidecar: {JsonPath}: {Message} ({ErrorType})", SanitizeForLog(jsonPath), ex.Message, ex.GetType().Name);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to validate JSON sidecar: {JsonPath}: {Message} ({ErrorType})", SanitizeForLog(jsonPath), ex.Message, ex.GetType().Name);
                return false;
            }
        }

        /// <summary>Sanitizes a string for logging by replacing newline characters to prevent log forging.</summary>
        private static string SanitizeForLog(string value)
        {
            return value.Replace('\r', '_').Replace('\n', '_');
        }
    }
}
