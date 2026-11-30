namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only chime keys that have no other column: the night light (chimes settings.night_light_settings), the multi network preference and the order and tip
    /// audio ids. 1:1 with the device, replaced on each sync. Every column is null when Ring did not send the key.
    /// </summary>
    public class RingDeviceChimeSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring night_light_settings.duration.</summary>
        public int? NightLightDuration { get; set; }

        /// <summary>Ring night_light_settings.flashing.</summary>
        public bool? NightLightFlashing { get; set; }

        /// <summary>Ring night_light_settings.light_level.</summary>
        public int? NightLightLightLevel { get; set; }

        /// <summary>Ring night_light_settings.light_sensor_enabled.</summary>
        public bool? NightLightLightSensorEnabled { get; set; }

        /// <summary>Ring night_light_settings.luma_light_threshold.</summary>
        public int? NightLightLumaLightThreshold { get; set; }

        /// <summary>Ring night_light_settings.schedule_enabled.</summary>
        public bool? NightLightScheduleEnabled { get; set; }

        /// <summary>Ring night_light_settings.start_time, as Ring sends it.</summary>
        public string? NightLightStartTime { get; set; }

        /// <summary>Ring night_light_settings.stop_time, as Ring sends it.</summary>
        public string? NightLightStopTime { get; set; }

        /// <summary>Ring network_settings.multi_net_pref.</summary>
        public int? NetworkMultiNetPref { get; set; }

        /// <summary>Ring order_audio_id.</summary>
        public string? OrderAudioId { get; set; }

        /// <summary>Ring order_audio_user_id.</summary>
        public string? OrderAudioUserId { get; set; }

        /// <summary>Ring tip_audio_id.</summary>
        public string? TipAudioId { get; set; }

        /// <summary>Ring tip_audio_user_id.</summary>
        public string? TipAudioUserId { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
