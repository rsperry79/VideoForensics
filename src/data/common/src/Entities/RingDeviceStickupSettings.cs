namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only stickup cam keys that sit at the settings root (motion, night, light and stream keys with no other column). 1:1 with the device, replaced
    /// on each sync. Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDeviceStickupSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring settings.active_motion_filter.</summary>
        public string? ActiveMotionFilter { get; set; }

        /// <summary>Ring settings.data_collection_enabled.</summary>
        public bool? DataCollectionEnabled { get; set; }

        /// <summary>Ring settings.device_placement_info, as Ring sends it.</summary>
        public string? DevicePlacementInfo { get; set; }

        /// <summary>Ring settings.enable_audio.</summary>
        public bool? EnableAudio { get; set; }

        /// <summary>Ring settings.enable_ir.</summary>
        public int? EnableIr { get; set; }

        /// <summary>Ring settings.enable_ir_led.</summary>
        public bool? EnableIrLed { get; set; }

        /// <summary>Ring settings.enable_pir_validation.</summary>
        public bool? EnablePirValidation { get; set; }

        /// <summary>Ring settings.enable_rlmd.</summary>
        public bool? EnableRlmd { get; set; }

        /// <summary>Ring settings.ir_led_brightness.</summary>
        public int? IrLedBrightness { get; set; }

        /// <summary>Ring settings.luma_light_threshold.</summary>
        public int? LumaLightThreshold { get; set; }

        /// <summary>Ring settings.luma_night_threshold.</summary>
        public int? LumaNightThreshold { get; set; }

        /// <summary>Ring settings.max_resolution_mode.</summary>
        public int? MaxResolutionMode { get; set; }

        /// <summary>Ring settings.max_resolution_mode_eligible.</summary>
        public bool? MaxResolutionModeEligible { get; set; }

        /// <summary>Ring settings.mic_volume.</summary>
        public int? MicVolume { get; set; }

        /// <summary>Ring settings.motion_snooze_privacy_timeout.</summary>
        public int? MotionSnoozePrivacyTimeout { get; set; }

        /// <summary>Ring settings.night_mode.</summary>
        public bool? NightMode { get; set; }

        /// <summary>Ring settings.power_mode.</summary>
        public string? PowerMode { get; set; }

        /// <summary>Ring settings.preroll_enabled.</summary>
        public bool? PrerollEnabled { get; set; }

        /// <summary>Ring settings.rlmd_distance.</summary>
        public int? RlmdDistance { get; set; }

        /// <summary>Ring settings.sensitivity.</summary>
        public int? Sensitivity { get; set; }

        /// <summary>Ring settings.stream_profile.</summary>
        public string? StreamProfile { get; set; }

        /// <summary>Ring settings.stream_setting.</summary>
        public int? StreamSetting { get; set; }

        /// <summary>Ring settings.voice_volume_powered.</summary>
        public int? VoicePowered { get; set; }

        /// <summary>Ring settings.pir_settings.sensitivity1.</summary>
        public int? PirSensitivity1 { get; set; }

        /// <summary>Ring settings.pir_settings.sensitivity2.</summary>
        public int? PirSensitivity2 { get; set; }

        /// <summary>Ring settings.pir_settings.sensitivity3.</summary>
        public int? PirSensitivity3 { get; set; }

        /// <summary>Ring settings.motion_zones.pir_settings.sensitivity1.</summary>
        public int? MotionZonesPirSensitivity1 { get; set; }

        /// <summary>Ring settings.motion_zones.pir_settings.sensitivity2.</summary>
        public int? MotionZonesPirSensitivity2 { get; set; }

        /// <summary>Ring settings.motion_zones.pir_settings.sensitivity3.</summary>
        public int? MotionZonesPirSensitivity3 { get; set; }

        /// <summary>Ring settings.motion_zones.pir_settings.zone_mask.</summary>
        public int? MotionZonesPirZoneMask { get; set; }

        /// <summary>Ring settings.lite_24x7.frequency_secs_powered.</summary>
        public int? Lite24x7FrequencySecsPowered { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
