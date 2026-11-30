namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only scalar settings from the settings.cv_settings object (the vehicle detection action; the natural-language search columns are on RingDeviceSettings). 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceCvSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring cv_settings.detection_types.animal.action.</summary>
        public string? DetectionTypesAnimalAction { get; set; }

        /// <summary>Ring cv_settings.motion_awareness.enabled.</summary>
        public bool? MotionAwarenessEnabled { get; set; }

        /// <summary>Ring cv_settings.protocol_types.hybrid.enabled.</summary>
        public bool? ProtocolTypesHybridEnabled { get; set; }

        /// <summary>Ring cv_settings.protocol_types.hybrid.observation_period_ms.</summary>
        public int? ProtocolTypesHybridObservationPeriodMs { get; set; }

        /// <summary>settings.cv_settings.detection_types.vehicle.action.</summary>
        public string? DetectionTypesVehicleAction { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
