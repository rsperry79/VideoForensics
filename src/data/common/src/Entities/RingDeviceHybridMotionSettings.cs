namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only stickup cam hybrid motion settings from the settings.hybrid_motion_zones object (object settings, PIR zone sensitivities and motion flags).
    /// The zone1..zone3 geometry is stored with the advanced zones. 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceHybridMotionSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring hybrid_motion_zones.active_motion_filter.</summary>
        public string? ActiveMotionFilter { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_motion_zones_enabled.</summary>
        public bool? AdvancedMotionZonesEnabled { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_motion_zones_type.</summary>
        public string? AdvancedMotionZonesType { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.human_detection_confidence.day.</summary>
        public double? HumanDetectionConfidenceDay { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.human_detection_confidence.night.</summary>
        public double? HumanDetectionConfidenceNight { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.motion_zone_overlap.day.</summary>
        public double? MotionZoneOverlapDay { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.motion_zone_overlap.night.</summary>
        public double? MotionZoneOverlapNight { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_size_maximum.day.</summary>
        public int? ObjectSizeMaximumDay { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_size_maximum.night.</summary>
        public int? ObjectSizeMaximumNight { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_size_minimum.day.</summary>
        public int? ObjectSizeMinimumDay { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_size_minimum.night.</summary>
        public int? ObjectSizeMinimumNight { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_time_overlap.day.</summary>
        public int? ObjectTimeOverlapDay { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_object_settings.object_time_overlap.night.</summary>
        public int? ObjectTimeOverlapNight { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone1_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone1Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone2_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone2Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone3_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone3Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone4_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone4Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone5_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone5Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.advanced_pir_motion_zones.zone6_sensitivity.</summary>
        public int? AdvancedPirMotionZonesZone6Sensitivity { get; set; }

        /// <summary>Ring hybrid_motion_zones.enable_audio.</summary>
        public bool? EnableAudio { get; set; }

        /// <summary>Ring hybrid_motion_zones.enable_ir.</summary>
        public int? EnableIr { get; set; }

        /// <summary>Ring hybrid_motion_zones.enable_pir_validation.</summary>
        public bool? EnablePirValidation { get; set; }

        /// <summary>Ring hybrid_motion_zones.enable_rlmd.</summary>
        public bool? EnableRlmd { get; set; }

        /// <summary>Ring hybrid_motion_zones.motion_snooze_privacy_timeout.</summary>
        public int? MotionSnoozePrivacyTimeout { get; set; }

        /// <summary>Ring hybrid_motion_zones.rlmd_distance.</summary>
        public int? RlmdDistance { get; set; }

        /// <summary>Ring hybrid_motion_zones.sensitivity.</summary>
        public int? Sensitivity { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
