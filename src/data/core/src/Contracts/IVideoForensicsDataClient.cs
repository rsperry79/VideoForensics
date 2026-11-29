using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;

namespace VideoForensics.Data.Core.Contracts
{
    /// <summary>Top-level facade for accessing the VideoForensics data layer.</summary>
    public interface IVideoForensicsDataClient
    {
        /// <summary>Registers a new device in the data store.</summary>
        Task<Device> RegisterDeviceAsync(Device device, CancellationToken ct);

        /// <summary>Checks if a media item was already downloaded for a given device and provider event ID.</summary>
        Task<bool> IsMediaAlreadyDownloadedAsync(Guid deviceId, string providerEventId, CancellationToken ct);

        /// <summary>Distinct video resolutions this device has produced; the fallback when no official spec is known. Default: none.</summary>
        Task<IReadOnlyList<string>> GetObservedVideoResolutionsAsync(Guid deviceId, CancellationToken ct)
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        /// <summary>Gets the download event record (if any) for a device/provider event ID, including failed attempts.</summary>
        Task<DownloadEvent?> GetDownloadEventAsync(Guid deviceId, string providerEventId, CancellationToken ct);

        /// <summary>
        /// Gets the stored Events row for a device/provider event ID, or null when there is none. Callers use it to skip a
        /// re-upsert of an event whose stored hashes already match. Default: none, so a client without the lookup always upserts.
        /// </summary>
        Task<Event?> GetEventAsync(Guid deviceId, string providerEventId, CancellationToken ct)
        {
            return Task.FromResult<Event?>(null);
        }

        /// <summary>
        /// Gets the stored path of the video already downloaded for an event, or null when there is none. Callers use this
        /// instead of recomputing the file name, because the name can change after the download (a detection type is added,
        /// or the file is renamed).
        /// </summary>
        Task<string?> GetDownloadedMediaPathAsync(Guid deviceId, string providerEventId, CancellationToken ct);

        /// <summary>
        /// Records a download event and associated media item(s) atomically via IUnitOfWork,
        /// along with an action log entry and any related detection metadata.
        /// </summary>
        Task<DownloadEvent> RecordDownloadEventAsync(
            DownloadEvent evt,
            MediaItem? media,
            CancellationToken ct,
            MediaItemDetection? detection = null,
            List<DetectedPerson>? persons = null,
            List<DetectionTypeOccurrence>? occurrences = null);

        /// <summary>
        /// Upserts an event record (independent of download status) by device ID + provider event ID,
        /// along with any related detection metadata. Call once when an event is discovered, and again
        /// once it's downloaded/hashed to enrich it.
        /// </summary>
        /// <summary>
        /// Runs the writes made inside <paramref name="writes"/> in one transaction, so a page of events commits once instead
        /// of once per event. Single-event writes made inside join this transaction.
        /// </summary>
        Task RunInBatchAsync(Func<Task> writes, CancellationToken ct);

        Task<Event> UpsertEventAsync(
            Event evt,
            CancellationToken ct,
            EventDetection? detection = null,
            List<EventDetectionZone>? zones = null,
            List<EventSecurityAlert>? alerts = null,
            List<EventDetectedPerson>? persons = null,
            List<EventDetectionTypeOccurrence>? occurrences = null);

        /// <summary>Returns the string ding ids of one device that a doorbot history id could match, read from the string-id feeds.</summary>
        Task<IReadOnlyList<string>> GetDingIdCandidatesAsync(long doorbotId, CancellationToken ct);

        /// <summary>Links the doorbot history row with the given numeric id to the Events row for its ding.</summary>
        Task LinkDoorbotHistoryEventAsync(string doorbotHistoryProviderEventId, Guid eventId, CancellationToken ct);

        /// <summary>Returns the Events row a doorbot history row links to, or null when it is not linked.</summary>
        Task<Event?> GetLinkedEventAsync(string doorbotHistoryProviderEventId, CancellationToken ct);

        /// <summary>Changes an existing Events row's provider event id to its string ding id, when no other row of the device holds it.</summary>
        Task RekeyLinkedEventAsync(Guid eventId, string newProviderEventId, CancellationToken ct);

        /// <summary>Resolves the effective start date for a download window, considering the watermark.</summary>
        Task<DateTime> GetWatermarkAsync(Guid deviceId, DateTime requestedStartDate, bool force, CancellationToken ct);

        /// <summary>Ensures a user and provider account exist, creating them if necessary.</summary>
        Task<(User User, ProviderAccount Account)> EnsureUserAndAccountAsync(
            string providerName,
            string providerUserKey,
            string displayName,
            string? email,
            CancellationToken ct);

        /// <summary>Ensures a location exists for a provider account, creating it if necessary.</summary>
        Task<Location> EnsureLocationAsync(
            Guid providerAccountId,
            string providerLocationId,
            string name,
            string? address,
            string? metadataJson = null,
            CancellationToken ct = default);

        /// <summary>
        /// Ensures a device exists for a location, creating or updating it as necessary. When <paramref name="details"/>
        /// is supplied, every detail column is written (a null field stores null); when null, existing detail columns are left as they are.
        /// </summary>
        Task<Device> EnsureDeviceAsync(
            Guid locationId,
            string providerDeviceId,
            string name,
            string type,
            bool? isOnline,
            CancellationToken ct = default,
            string? timeZoneId = null,
            VideoForensics.Core.Providers.Common.Contracts.DeviceDetailFields? details = null);

        /// <summary>Updates the device watermark to mark a successful download completion point for resumable batch downloads.</summary>
        Task UpdateDeviceWatermarkAsync(Guid deviceId, DateTime latestSuccessfulPullTime, CancellationToken ct);

        /// <summary>Gets the account-level download watermark; defaults to 181 days ago if not set.</summary>
        Task<DateTime> GetAccountDownloadWatermarkAsync(Guid providerAccountId, CancellationToken ct);

        /// <summary>Updates the account-level download watermark to track the latest successful batch download completion.</summary>
        Task UpdateAccountDownloadWatermarkAsync(Guid providerAccountId, DateTime latestDownloadTime, CancellationToken ct);

        /// <summary>Records a time-series device health metric.</summary>
        Task<DeviceHealth> RecordDeviceHealthAsync(DeviceHealth health, CancellationToken ct);

        /// <summary>
        /// Records a provider device kind the reference catalog does not list, so the database knows it exists. Does nothing when
        /// the kind already has a row. The provider decides whether a kind is unknown; this only writes the row.
        /// </summary>
        Task EnsureDeviceModelAsync(string provider, string kind, string family, CancellationToken ct);

        /// <summary>
        /// Upserts a device's capability, feature and alert rows and links Devices.DeviceHealthId /
        /// DeviceFeaturesId. Null capabilities/features and an empty or null alert list leave existing rows untouched.
        /// </summary>
        Task RecordDeviceDetailsAsync(
            Guid deviceId,
            Guid? healthId,
            DeviceCapabilities? capabilities,
            DeviceFeatures? features,
            IReadOnlyList<DeviceAlerts>? alerts,
            CancellationToken ct,
            DeviceSettingsChildren? settings = null);

        /// <summary>
        /// Writes a device's scalar detail columns and records one setting-change row per value that changed, in one transaction.
        /// Identity, name, type, location and the response hash are left untouched. A device that is not stored yet is skipped.
        /// </summary>
        Task UpdateDeviceDetailFieldsAsync(
            Guid deviceId,
            VideoForensics.Core.Providers.Common.Contracts.DeviceDetailFields details,
            CancellationToken ct);

        /// <summary>Records a failed provider API call's status code/response body against the event it was attempting to download, for diagnosing why an event is unavailable (e.g. deleted vs. never available).</summary>
        Task RecordProviderApiErrorAsync(ProviderApiErrorLog entry, CancellationToken ct);

        /// <summary>Gets the credential repository for direct credential access.</summary>
        ICredentialRepository Credentials { get; }

        /// <summary>Gets the integrity verification service for file hash operations.</summary>
        IIntegrityVerificationService IntegrityVerification { get; }

        /// <summary>Gets the action log repository for audit trail access.</summary>
        IActionLogRepository ActionLog { get; }
    }
}
