namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only device feature keys that the typed feature rows do not name: stickup cam motion and light features and unusual alert learning, and doorbot
    /// chime auto detect and package warning. 1:1 with the device, replaced on each sync. Every column is null when Ring did not send the key.
    /// The package warning activation reasons are an array and are stored in the setting list rows.
    /// </summary>
    public class RingDeviceFeatures
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring features.advanced_motion_enabled (stickup cams).</summary>
        public bool? AdvancedMotionEnabled { get; set; }

        /// <summary>Ring features.live_view_pip_mode (stickup cams).</summary>
        public string? LivePipMode { get; set; }

        /// <summary>Ring features.motion_stop_edge_eligible (stickup cams).</summary>
        public bool? MotionStopEdgeEligible { get; set; }

        /// <summary>Ring features.night_vision_enabled (stickup cams).</summary>
        public bool? NightVisionEnabled { get; set; }

        /// <summary>Ring features.people_only_enabled (stickup cams).</summary>
        public bool? PeopleOnlyEnabled { get; set; }

        /// <summary>Ring features.ptz_setup_complete (stickup cams).</summary>
        public bool? PtzSetupComplete { get; set; }

        /// <summary>Ring features.shadow_correction_enabled (stickup cams).</summary>
        public bool? ShadowCorrectionEnabled { get; set; }

        /// <summary>Ring features.show_radar_data (stickup cams).</summary>
        public bool? ShowRadarData { get; set; }

        /// <summary>Ring features.unusual_alert.learning.state (stickup cams).</summary>
        public string? UnusualAlertLearningState { get; set; }

        /// <summary>Ring features.chime_auto_detect_capable (doorbots).</summary>
        public bool? ChimeAutoDetectCapable { get; set; }

        /// <summary>Ring features.package_warning.activation_eligible (doorbots).</summary>
        public bool? PackageWarningActivationEligible { get; set; }

        /// <summary>Ring features.package_warning.active (doorbots).</summary>
        public bool? PackageWarningActive { get; set; }

        /// <summary>Ring features.package_warning.automation_eligible (doorbots).</summary>
        public bool? PackageWarningAutomationEligible { get; set; }

        /// <summary>Ring features.package_warning.enabled (doorbots).</summary>
        public bool? PackageWarningEnabled { get; set; }

        /// <summary>Ring features.package_warning.expires_at, as Ring sends it (doorbots).</summary>
        public string? PackageWarningExpiresAt { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
