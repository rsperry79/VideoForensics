namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only floodlight keys from the settings.floodlight_settings object (always on, duration, relay, priority and schedule). 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Brightness and always_on_duration keep their existing columns.
    /// </summary>
    public class RingDeviceFloodlightSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring floodlight_settings.adaptive_lights_brightness_enabled.</summary>
        public bool? AdaptiveLightsBrightnessEnabled { get; set; }

        /// <summary>Ring floodlight_settings.always_on.</summary>
        public bool? AlwaysOn { get; set; }

        /// <summary>Ring floodlight_settings.duration.</summary>
        public int? Duration { get; set; }

        /// <summary>Ring floodlight_settings.enable_relay.</summary>
        public bool? EnableRelay { get; set; }

        /// <summary>Ring floodlight_settings.priority.</summary>
        public int? Priority { get; set; }

        /// <summary>Ring floodlight_settings.always_on_duration_secs.</summary>
        public int? AlwaysOnDurationSecs { get; set; }

        /// <summary>Ring floodlight_settings.scheduled_end_time, as Ring sends it.</summary>
        public string? ScheduledEndTime { get; set; }

        /// <summary>Ring floodlight_settings.scheduled_start_time, as Ring sends it.</summary>
        public string? ScheduledStartTime { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
