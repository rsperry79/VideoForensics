namespace VideoForensics.Data.Common.Entities
{
    /// <summary>
    /// Ring-only health readings from the ring_devices <c>health</c> object (1:1 with the device, replaced with <see cref="DeviceReportedHealth"/>).
    /// Typed columns named after the Ring key; null means Ring did not send the key. Types of keys null in every sample are best guesses.
    /// </summary>
    public class RingDeviceHealthExtras
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }

        /// <summary>Ring health.active_battery (stickup cams).</summary>
        public int? ActiveBattery { get; set; }

        /// <summary>Ring health.battery_level (stickup cams).</summary>
        public int? BatteryLevel { get; set; }

        /// <summary>Ring health.privacy_cover_enabled (stickup cams).</summary>
        public bool? PrivacyCoverEnabled { get; set; }

        /// <summary>Ring health.rssi_risk_level (stickup cams).</summary>
        public string? RssiRiskLevel { get; set; }

        /// <summary>Ring health.second_battery_percentage (stickup cams).</summary>
        public int? SecondBatteryPercentage { get; set; }

        /// <summary>Ring health.second_battery_temp, raw as Ring sends it (deci-kelvin; not converted).</summary>
        public double? SecondBatteryTempRaw { get; set; }

        /// <summary>Ring health.second_battery_voltage (stickup cams).</summary>
        public double? SecondBatteryVoltage { get; set; }

        /// <summary>Ring camera_location_indoor (stickup cams).</summary>
        public bool? CameraLocationIndoor { get; set; }

        /// <summary>Ring facing_window (stickup cams).</summary>
        public string? FacingWindow { get; set; }

        /// <summary>Ring night_mode_status (stickup cams).</summary>
        public string? NightModeStatus { get; set; }

        /// <summary>Ring ring_cam_light_installed (stickup cams).</summary>
        public bool? RingCamLightInstalled { get; set; }

        /// <summary>Ring ring_cam_setup_flow (stickup cams).</summary>
        public string? RingCamSetupFlow { get; set; }

        /// <summary>Ring chime alerts.rssi.</summary>
        public double? AlertRssi { get; set; }

        /// <summary>Ring alerts.battery (stickup cams).</summary>
        public string? AlertBattery { get; set; }

        /// <summary>Ring alerts.ota_status (stickup cams).</summary>
        public string? AlertOtaStatus { get; set; }

        /// <summary>Ring alerts.privacy_cover_enabled (stickup cams).</summary>
        public bool? AlertPrivacyCoverEnabled { get; set; }

        /// <summary>Ring alerts.sidewalk_connection (stickup cams and doorbots).</summary>
        public string? AlertSidewalkConnection { get; set; }

        /// <summary>Ring health.device_type.</summary>
        public string? DeviceType { get; set; }

        /// <summary>Ring health.firmware_version.</summary>
        public string? FirmwareVersion { get; set; }

        /// <summary>Ring health.firmware_version_status.</summary>
        public string? FirmwareVersionStatus { get; set; }

        /// <summary>Ring health.external_connection.</summary>
        public bool? ExternalConnection { get; set; }

        /// <summary>Ring health.network_connection_value.</summary>
        public string? NetworkConnectionValue { get; set; }

        /// <summary>Ring health.night_mode_on.</summary>
        public bool? NightModeOn { get; set; }

        /// <summary>Ring health.ota_status.</summary>
        public string? OtaStatus { get; set; }

        /// <summary>Ring health.rss_connected.</summary>
        public bool? RssConnected { get; set; }

        /// <summary>Ring health.rssi_category.</summary>
        public string? RssiCategory { get; set; }

        /// <summary>Ring health.battery_percentage_category.</summary>
        public string? BatteryPercentageCategory { get; set; }

        /// <summary>Ring health.battery_voltage_category.</summary>
        public string? BatteryVoltageCategory { get; set; }

        /// <summary>Ring health.battery_present.</summary>
        public bool? BatteryPresent { get; set; }

        /// <summary>Ring health.battery_percentage.</summary>
        public int? BatteryPercentage { get; set; }

        /// <summary>Ring health.battery_voltage.</summary>
        public decimal? BatteryVoltage { get; set; }

        /// <summary>Ring health.second_battery_percentage_category.</summary>
        public string? SecondBatteryPercentageCategory { get; set; }

        /// <summary>Ring health.second_battery_voltage_category.</summary>
        public string? SecondBatteryVoltageCategory { get; set; }

        /// <summary>Ring health.sidewalk_connection.</summary>
        public bool? SidewalkConnection { get; set; }

        /// <summary>Ring health.transformer_voltage.</summary>
        public decimal? TransformerVoltage { get; set; }

        /// <summary>Ring health.transformer_voltage_category.</summary>
        public string? TransformerVoltageCategory { get; set; }

        /// <summary>Ring health.transformer_score.</summary>
        public string? TransformerScore { get; set; }

        /// <summary>Ring health.packet_loss.</summary>
        public double? PacketLoss { get; set; }

        /// <summary>Ring health.packet_loss_category.</summary>
        public string? PacketLossCategory { get; set; }

        /// <summary>Ring health.hatch_open.</summary>
        public bool? HatchOpen { get; set; }

        /// <summary>Ring health.vod_enabled.</summary>
        public bool? VodEnabled { get; set; }

        /// <summary>Unix epoch seconds (UTC) of the last bandwidth measurement.</summary>
        public long? BandwidthLastTime { get; set; }

        /// <summary>Ring health.wifi_is_ring_network.</summary>
        public bool? WifiIsRingNetwork { get; set; }

        /// <summary>Ring health.wifi_name.</summary>
        public string? WifiName { get; set; }

        /// <summary>Ring health.package_warning_active.</summary>
        public bool? PackageWarningActive { get; set; }

        /// <summary>Ring health.ext_power_state.</summary>
        public int? ExtPowerState { get; set; }

        /// <summary>Ring health.ptz_connected.</summary>
        public bool? PtzConnected { get; set; }

        /// <summary>Ring doorbot-health device_health.battery_hatch_open. Null in every sample: a string is a guess, other JSON types are noted and not stored.</summary>
        public string? BatteryHatchOpen { get; set; }

        /// <summary>Ring doorbot-health device_health.battery_percentage_2 (second battery). Null in every sample: string is a guess.</summary>
        public string? BatteryPercentage2 { get; set; }

        /// <summary>Ring doorbot-health device_health.battery_voltage_2 (second battery). Null in every sample: string is a guess.</summary>
        public string? BatteryVoltage2 { get; set; }

        /// <summary>Ring health.channel (Wi-Fi channel, sent as a string).</summary>
        public string? Channel { get; set; }

        /// <summary>Ring health.egress_tx_rate (sent as a numeric string).</summary>
        public decimal? EgressTxRate { get; set; }

        /// <summary>Ring health.egress_tx_rate_category.</summary>
        public string? EgressTxRateCategory { get; set; }

        /// <summary>Ring health.fast_ping_hop1_score (sent as a numeric string).</summary>
        public decimal? FastPingHop1Score { get; set; }

        /// <summary>Ring health.tx_rate.</summary>
        public int? TxRate { get; set; }

        /// <summary>Ring health.current_bandwidth_category.</summary>
        public string? CurrentBandwidthCategory { get; set; }

        /// <summary>Ring health.pref_run_mode.</summary>
        public string? PrefRunMode { get; set; }

        /// <summary>Ring health.run_mode.</summary>
        public string? RunMode { get; set; }

        /// <summary>Ring health.ac_power.</summary>
        public int? AcPower { get; set; }

        /// <summary>Ring health.battery_save.</summary>
        public bool? BatterySave { get; set; }

        /// <summary>Ring health.encryption_group_error.</summary>
        public int? EncryptionGroupError { get; set; }

        /// <summary>Ring health.iperf_tcp_throughput (sent as text with a unit, e.g. "40398 Kbps").</summary>
        public string? IperfTcpThroughput { get; set; }

        /// <summary>Ring chime health.night_light_state.</summary>
        public bool? NightLightState { get; set; }

        /// <summary>UTC time this row was written by a sync (not a Ring value).</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
