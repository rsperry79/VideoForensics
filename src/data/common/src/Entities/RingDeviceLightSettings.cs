namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only stickup cam light keys: the light_settings object (always on duration, duration) and light_schedule_settings (start and end hour and minute).
    /// 1:1 with the device, replaced on each sync. Every column is null when Ring did not send the key.
    /// </summary>
    public class RingDeviceLightSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring light_settings.always_on_duration.</summary>
        public int? AlwaysOnDuration { get; set; }

        /// <summary>Ring light_settings.always_on_duration_secs.</summary>
        public int? AlwaysOnDurationSecs { get; set; }

        /// <summary>Ring light_settings.duration.</summary>
        public int? Duration { get; set; }

        /// <summary>Ring light_schedule_settings.start_hour.</summary>
        public int? StartHour { get; set; }

        /// <summary>Ring light_schedule_settings.start_minute.</summary>
        public int? StartMinute { get; set; }

        /// <summary>Ring light_schedule_settings.end_hour.</summary>
        public int? EndHour { get; set; }

        /// <summary>Ring light_schedule_settings.end_minute.</summary>
        public int? EndMinute { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
