namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only Wi-Fi settings from the settings.network_settings object. 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceNetworkSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring network_settings.max_dtim_count.</summary>
        public int? MaxDtimCount { get; set; }

        /// <summary>Ring network_settings.target_wifi_sleep_time.</summary>
        public int? TargetWifiSleepTime { get; set; }

        /// <summary>Ring network_settings.wifi_debug_flag.</summary>
        public bool? WifiDebugFlag { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
