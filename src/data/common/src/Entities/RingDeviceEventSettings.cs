namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only event durations from the settings.event_settings object (alarm, ding, key access, motion and on demand linked recordings). 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceEventSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring event_settings.alarm.battery_powered_duration_s.</summary>
        public int? AlarmBatteryPoweredDurationS { get; set; }

        /// <summary>Ring event_settings.alarm.line_powered_duration_s.</summary>
        public int? AlarmLinePoweredDurationS { get; set; }

        /// <summary>Ring event_settings.ding.battery_powered_duration_s.</summary>
        public int? DingBatteryPoweredDurationS { get; set; }

        /// <summary>Ring event_settings.ding.line_powered_duration_s.</summary>
        public int? DingLinePoweredDurationS { get; set; }

        /// <summary>Ring event_settings.key_access.max_duration_s.</summary>
        public int? KeyAccessMaxDurationS { get; set; }

        /// <summary>Ring event_settings.motion.battery_powered_max_duration_s.</summary>
        public int? MotionBatteryPoweredMaxDurationS { get; set; }

        /// <summary>Ring event_settings.motion.line_powered_max_duration_s.</summary>
        public int? MotionLinePoweredMaxDurationS { get; set; }

        /// <summary>Ring event_settings.motion.min_duration_s.</summary>
        public int? MotionMinDurationS { get; set; }

        /// <summary>Ring event_settings.on_demand_linked.battery_powered_duration_s.</summary>
        public int? OnDemandLinkedBatteryPoweredDurationS { get; set; }

        /// <summary>Ring event_settings.on_demand_linked.line_powered_duration_s.</summary>
        public int? OnDemandLinkedLinePoweredDurationS { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
