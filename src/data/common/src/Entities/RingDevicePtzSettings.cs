namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only PTZ settings from the settings.ptz_settings object (mode, auto scan, and pan and tilt movement and positions). 1:1 with the device, replaced on each sync.
    /// Every column is null when Ring did not send the key. Typed columns are named after the Ring key path.
    /// </summary>
    public class RingDevicePtzSettings
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring ptz_settings.mode.</summary>
        public string? Mode { get; set; }

        /// <summary>Ring ptz_settings.auto_scan.pause_ms.</summary>
        public int? AutoScanPauseMs { get; set; }

        /// <summary>Ring ptz_settings.auto_scan.step_size.</summary>
        public int? AutoScanStepSize { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.movement.max_acceleration.</summary>
        public int? PanMovementMaxAcceleration { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.movement.max_speed.</summary>
        public int? PanMovementMaxSpeed { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.movement.step_size.</summary>
        public int? PanMovementStepSize { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.positions.default.</summary>
        public int? PanPositionsDefault { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.positions.max.</summary>
        public int? PanPositionsMax { get; set; }

        /// <summary>Ring ptz_settings.pan_settings.positions.min.</summary>
        public int? PanPositionsMin { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.movement.max_acceleration.</summary>
        public int? TiltMovementMaxAcceleration { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.movement.max_speed.</summary>
        public int? TiltMovementMaxSpeed { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.movement.step_size.</summary>
        public int? TiltMovementStepSize { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.positions.default.</summary>
        public int? TiltPositionsDefault { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.positions.max.</summary>
        public int? TiltPositionsMax { get; set; }

        /// <summary>Ring ptz_settings.tilt_settings.positions.min.</summary>
        public int? TiltPositionsMin { get; set; }

        /// <summary>UTC time this row was written by a sync (not a provider value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
