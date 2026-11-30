namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only roaming settings from the settings.roaming_settings object. 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceRoamingSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring roaming_settings.beacon_miss_threshold.</summary>
        public int? BeaconMissThreshold { get; set; }

        /// <summary>Ring roaming_settings.max_daily_multi_channel_roam_count.</summary>
        public int? MaxDailyMultiChannelRoamCount { get; set; }

        /// <summary>Ring roaming_settings.rssi_delta.</summary>
        public int? RssiDelta { get; set; }

        /// <summary>Ring roaming_settings.rssi_threshold.</summary>
        public int? RssiThreshold { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
