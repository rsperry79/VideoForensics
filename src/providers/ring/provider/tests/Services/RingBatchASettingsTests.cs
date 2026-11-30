using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Device settings keys that had no column: PTZ, radar, roaming, network and sheila groups, plus flat keys added to the advanced motion, cv and misc rows.
    /// Each one is read into its group row.
    /// </summary>
    public class RingBatchASettingsTests
    {
        private const string Settings =
            "{\"ptz_settings\":{\"mode\":\"auto\",\"auto_scan\":{\"pause_ms\":1500,\"step_size\":10}," +
            "\"pan_settings\":{\"movement\":{\"max_acceleration\":4,\"max_speed\":30,\"step_size\":2},\"positions\":{\"default\":0,\"max\":180,\"min\":-180}}," +
            "\"tilt_settings\":{\"movement\":{\"max_acceleration\":3,\"max_speed\":20,\"step_size\":1},\"positions\":{\"default\":45,\"max\":90,\"min\":0}}}," +
            "\"radar_settings\":{\"auto_motion_sensitivity_enabled\":true,\"bev_rtp_enabled\":false,\"bez_feature_enabled\":true," +
            "\"bez_filtering_enabled\":false,\"birds_eye_view_enabled\":true,\"installation_height\":3}," +
            "\"roaming_settings\":{\"beacon_miss_threshold\":5,\"max_daily_multi_channel_roam_count\":12,\"rssi_delta\":-7,\"rssi_threshold\":-70}," +
            "\"network_settings\":{\"max_dtim_count\":3,\"target_wifi_sleep_time\":100,\"wifi_debug_flag\":true}," +
            "\"keep_alive_settings\":{\"keep_alive\":1,\"sheila\":{\"host\":\"ka.example\",\"security_fqdn\":\"ka-sec.example\"}}," +
            "\"lite_24x7\":{\"mode_properties\":{\"sheila\":{\"host\":\"lite.example\",\"security_fqdn\":\"lite-sec.example\"}}}," +
            "\"sheila_settings\":{\"offline_module\":{\"host\":\"off.example\",\"security_fqdn\":\"off-sec.example\"}}," +
            "\"light_snooze_settings\":{\"always_on\":true}," +
            "\"audio_settings\":{\"enable_live_view_audio_override_24x7\":true}," +
            "\"volume_settings\":{\"voice_volume_powered\":7}," +
            "\"advanced_motion_settings\":{\"active_motion_filter\":\"human\",\"sensitivity\":4," +
            "\"advanced_object_settings\":{\"human_detection_confidence\":{\"day\":0.5,\"night\":0.6}," +
            "\"motion_zone_overlap\":{\"day\":0.1,\"night\":0.2},\"object_size_maximum\":{\"day\":90,\"night\":80}," +
            "\"object_size_minimum\":{\"day\":5,\"night\":6},\"object_time_overlap\":{\"day\":2,\"night\":3}}}," +
            "\"cv_settings\":{\"detection_types\":{\"animal\":{\"action\":\"record\"}},\"motion_awareness\":{\"enabled\":true}," +
            "\"protocol_types\":{\"hybrid\":{\"enabled\":true,\"observation_period_ms\":750}}}}";

        private static RingDeviceSettingGroupRows Groups()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Settings)!;
            return RingDeviceSettingsParser.Parse(true, fields, null).Groups!;
        }

        [Fact]
        public void RingDeviceSettingsParser_PtzSettings_MapToThePtzGroupRow()
        {
            var ptz = Groups().Ptz!;

            Assert.Equal("auto", ptz.Mode);
            Assert.Equal(1500, ptz.AutoScanPauseMs);
            Assert.Equal(10, ptz.AutoScanStepSize);
            Assert.Equal(4, ptz.PanMovementMaxAcceleration);
            Assert.Equal(30, ptz.PanMovementMaxSpeed);
            Assert.Equal(2, ptz.PanMovementStepSize);
            Assert.Equal(0, ptz.PanPositionsDefault);
            Assert.Equal(180, ptz.PanPositionsMax);
            Assert.Equal(-180, ptz.PanPositionsMin);
            Assert.Equal(3, ptz.TiltMovementMaxAcceleration);
            Assert.Equal(20, ptz.TiltMovementMaxSpeed);
            Assert.Equal(1, ptz.TiltMovementStepSize);
            Assert.Equal(45, ptz.TiltPositionsDefault);
            Assert.Equal(90, ptz.TiltPositionsMax);
            Assert.Equal(0, ptz.TiltPositionsMin);
        }

        [Fact]
        public void RingDeviceSettingsParser_RadarRoamingNetwork_MapToTheirGroupRows()
        {
            RingDeviceSettingGroupRows groups = Groups();

            Assert.True(groups.Radar!.AutoMotionSensitivityEnabled);
            Assert.False(groups.Radar.BevRtpEnabled);
            Assert.True(groups.Radar.BezFeatureEnabled);
            Assert.False(groups.Radar.BezFilteringEnabled);
            Assert.True(groups.Radar.BirdsEyeViewEnabled);
            Assert.Equal(3, groups.Radar.InstallationHeight);
            Assert.Equal(5, groups.Roaming!.BeaconMissThreshold);
            Assert.Equal(12, groups.Roaming.MaxDailyMultiChannelRoamCount);
            Assert.Equal(-7, groups.Roaming.RssiDelta);
            Assert.Equal(-70, groups.Roaming.RssiThreshold);
            Assert.Equal(3, groups.Network!.MaxDtimCount);
            Assert.Equal(100, groups.Network.TargetWifiSleepTime);
            Assert.True(groups.Network.WifiDebugFlag);
        }

        [Fact]
        public void RingDeviceSettingsParser_SheilaHosts_MapToTheSheilaGroupRow()
        {
            var sheila = Groups().Sheila!;

            Assert.Equal("ka.example", sheila.KeepAliveSheilaHost);
            Assert.Equal("ka-sec.example", sheila.KeepAliveSheilaSecurityFqdn);
            Assert.Equal("lite.example", sheila.LiteSheilaHost);
            Assert.Equal("lite-sec.example", sheila.LiteSheilaSecurityFqdn);
            Assert.Equal("off.example", sheila.OfflineModuleHost);
            Assert.Equal("off-sec.example", sheila.OfflineModuleSecurityFqdn);
        }

        [Fact]
        public void RingDeviceSettingsParser_FlatKeys_MapToTheirExistingGroupRows()
        {
            RingDeviceSettingGroupRows groups = Groups();

            Assert.Equal(1, groups.Misc!.KeepAlive);
            Assert.True(groups.Misc.LightSnoozeAlwaysOn);
            Assert.True(groups.Misc.AudioEnableLiveViewAudioOverride24x7);
            Assert.Equal(7, groups.Misc.VolumeVoicePowered);
            Assert.Equal("human", groups.AdvancedMotion!.ActiveMotionFilter);
            Assert.Equal(4, groups.AdvancedMotion.Sensitivity);
            Assert.Equal(0.5, groups.AdvancedMotion.HumanDetectionConfidenceDay);
            Assert.Equal(0.6, groups.AdvancedMotion.HumanDetectionConfidenceNight);
            Assert.Equal(0.1, groups.AdvancedMotion.MotionZoneOverlapDay);
            Assert.Equal(0.2, groups.AdvancedMotion.MotionZoneOverlapNight);
            Assert.Equal(90, groups.AdvancedMotion.ObjectSizeMaximumDay);
            Assert.Equal(80, groups.AdvancedMotion.ObjectSizeMaximumNight);
            Assert.Equal(5, groups.AdvancedMotion.ObjectSizeMinimumDay);
            Assert.Equal(6, groups.AdvancedMotion.ObjectSizeMinimumNight);
            Assert.Equal(2, groups.AdvancedMotion.ObjectTimeOverlapDay);
            Assert.Equal(3, groups.AdvancedMotion.ObjectTimeOverlapNight);
            Assert.Equal("record", groups.Cv!.DetectionTypesAnimalAction);
            Assert.True(groups.Cv.MotionAwarenessEnabled);
            Assert.True(groups.Cv.ProtocolTypesHybridEnabled);
            Assert.Equal(750, groups.Cv.ProtocolTypesHybridObservationPeriodMs);
        }
    }
}
