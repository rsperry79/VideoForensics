namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only radar settings from the settings.radar_settings object. 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceRadarSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring radar_settings.auto_motion_sensitivity_enabled.</summary>
        public bool? AutoMotionSensitivityEnabled { get; set; }

        /// <summary>Ring radar_settings.bev_rtp_enabled.</summary>
        public bool? BevRtpEnabled { get; set; }

        /// <summary>Ring radar_settings.bez_feature_enabled.</summary>
        public bool? BezFeatureEnabled { get; set; }

        /// <summary>Ring radar_settings.bez_filtering_enabled.</summary>
        public bool? BezFilteringEnabled { get; set; }

        /// <summary>Ring radar_settings.birds_eye_view_enabled.</summary>
        public bool? BirdsEyeViewEnabled { get; set; }

        /// <summary>Ring radar_settings.installation_height.</summary>
        public int? InstallationHeight { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
