using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>Typed parsing of the settings keys that become the endpoint group rows: the RingDevice group tables, the misc table, and the snooze and threshold child rows.</summary>
    public class RingSettingGroupRowsParserTests
    {
        [Fact]
        public void RingDeviceSettingGroupRowsParser_VideoSettingsUnmappedKeys_MapToTheirColumns()
        {
            RingSettingsGroups groups = RingDeviceSettingsParser.Parse(true, Fields("""
                {"video_settings": {"ae_mask": "", "aibe_streaming": false, "brightness_powered": 16,
                   "clip_length_24x7_max": 120, "clip_length_24x7_min": 20, "clip_length_max_powered": 125,
                   "congestion_control": "gcc", "dstr_optimiser": false, "early_stream_start_enabled": false,
                   "enable_high_fps": false, "flick_elim_mode": 0, "hevc_enabled": true, "ir_led_brightness": 40,
                   "ltrf_enabled": false, "max_resolution_mode": 1, "preroll_enabled": true, "qos_policies": 0,
                   "rtp_payload_format": 0, "tsvc_enabled": false, "video_quality_mode": 0, "video_rotation_angle": 0}}
                """), null);

            RingDeviceVideoSettings video = Assert.IsType<RingDeviceSettingGroupRows>(groups.Groups).Video!;
            Assert.Equal(string.Empty, video.AeMask);
            Assert.False(video.AibeStreaming);
            Assert.Equal(16, video.BrightnessPowered);
            Assert.Equal(120, video.ClipLength24x7Max);
            Assert.Equal(20, video.ClipLength24x7Min);
            Assert.Equal(125, video.ClipLengthMaxPowered);
            Assert.Equal("gcc", video.CongestionControl);
            Assert.False(video.DstrOptimiser);
            Assert.False(video.EarlyStreamStartEnabled);
            Assert.False(video.EnableHighFps);
            Assert.Equal(0, video.FlickElimMode);
            Assert.True(video.HevcEnabled);
            Assert.Equal(40, video.IrLedBrightness);
            Assert.False(video.LtrfEnabled);
            Assert.Equal(1, video.MaxResolutionMode);
            Assert.True(video.PrerollEnabled);
            Assert.Equal(0, video.QosPolicies);
            Assert.Equal(0, video.RtpPayloadFormat);
            Assert.False(video.TsvcEnabled);
            Assert.Equal(0, video.VideoQualityMode);
            Assert.Equal(0, video.VideoRotationAngle);
        }

        private static Dictionary<string, JsonElement> Fields(string json)
        {
            return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_VideoAndMotionKeys_MapToTheirColumns()
        {
            RingSettingsGroups groups = RingDeviceSettingsParser.Parse(true, Fields("""
                {"video_settings": {"exposure_control": 2, "aspect_ratio": "fake-ratio", "hdr_enable": true,
                   "ignore_zones": {"zone1": {"name": "Zone A", "state": 1, "vertex1": {"x": 1, "y": 0}}}},
                 "motion_settings": {"enable_ir": 1, "advanced_motion_detection_enabled": true, "loitering_threshold": 3,
                   "advanced_pir_motion_zones": {"zone1_sensitivity": 7}}}
                """), null);

            RingDeviceSettingGroupRows rows = Assert.IsType<RingDeviceSettingGroupRows>(groups.Groups);
            RingDeviceVideoSettings video = rows.Video!;
            Assert.Equal(2, video.ExposureControl);
            Assert.Equal("fake-ratio", video.AspectRatio);
            Assert.True(video.HdrEnable);
            Assert.Equal("Zone A", video.IgnoreZonesZone1Name);
            Assert.Equal(1, video.IgnoreZonesZone1State);
            Assert.Equal(1, video.IgnoreZonesZone1Vertex1X);
            Assert.Equal(0, video.IgnoreZonesZone1Vertex1Y);
            RingDeviceMotionSettings motion = rows.Motion!;
            Assert.Equal(1, motion.EnableIr);
            Assert.True(motion.AdvancedMotionDetectionEnabled);
            Assert.Equal(3, motion.LoiteringThreshold);
            Assert.Equal(7, motion.AdvancedPirMotionZonesZone1Sensitivity);
            Assert.Empty(groups.Unstored);
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_SnoozeAndThresholdArrays_BecomeChildRows()
        {
            RingSettingsGroups groups = RingDeviceSettingsParser.Parse(true, Fields("""
                {"motion_settings": {"motion_snooze_profile": [5, 15]},
                 "cv_settings": {"threshold_overrides": {"package_delivery": {"versions": [
                   {"version": "fake-v1", "values": [0.5, 0.75]}, {"version": "fake-v2", "values": [0.25]}]}}}}
                """), null);

            RingDeviceSettingGroupRows rows = groups.Groups!;
            Assert.Equal(2, rows.MotionSnoozeProfiles!.Count);
            Assert.Equal(0, rows.MotionSnoozeProfiles[0].Position);
            Assert.Equal(5, rows.MotionSnoozeProfiles[0].Value);
            Assert.Equal(15, rows.MotionSnoozeProfiles[1].Value);
            Assert.Equal(2, rows.CvThresholdVersions!.Count);
            Assert.Equal("fake-v2", rows.CvThresholdVersions[1].Version);
            Assert.Equal(1, rows.CvThresholdVersions[1].Position);
            Assert.Equal(3, rows.CvThresholdValues!.Count);
            Assert.Equal(1, rows.CvThresholdValues[2].VersionPosition);
            Assert.Equal(0, rows.CvThresholdValues[2].Position);
            Assert.Equal(0.25, rows.CvThresholdValues[2].Value);
            Assert.Empty(groups.Unstored);
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_SettingsObjectAbsent_LeavesGroupRowsNull()
        {
            RingSettingsGroups groups = RingDeviceSettingsParser.Parse(false, null, null);

            Assert.Null(groups.Groups);
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_EmptySettingsObject_WritesRowsOfNullsAndEmptyLists()
        {
            RingDeviceSettingGroupRows rows = RingDeviceSettingsParser.Parse(true, Fields("{}"), null).Groups!;

            Assert.NotNull(rows.Video);
            Assert.Null(rows.Video!.ExposureControl);
            Assert.NotNull(rows.Motion);
            Assert.Null(rows.Motion!.EnableIr);
            Assert.Empty(rows.MotionSnoozeProfiles!);
            Assert.Empty(rows.CvThresholdVersions!);
            Assert.Empty(rows.CvThresholdValues!);
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_WrongTypeNewKey_NotStoredAndNotedWithKindOnly()
        {
            RingSettingsGroups groups = RingDeviceSettingsParser.Parse(true, Fields("""{"video_settings": {"exposure_control": "SECRET-TEXT-4", "hdr_enable": null}}"""), null);

            RingDeviceVideoSettings video = groups.Groups!.Video!;
            Assert.Null(video.ExposureControl);
            Assert.Null(video.HdrEnable);
            string note = Assert.Single(groups.Unstored);
            Assert.StartsWith("video_settings.exposure_control not stored", note);
            Assert.Contains("String", note);
            Assert.DoesNotContain("SECRET-TEXT-4", note);
        }

        [Fact]
        public void RingDeviceSettingGroupRowsParser_TypedKeys_RemovedFromRemainderJson()
        {
            string? remainder = RingDeviceSettingGroupParser.RemainderJson(Fields("""
                {"video_settings": {"exposure_control": 2, "unmodeled_fake_key": "fake"},
                 "motion_settings": {"motion_snooze_profile": [5], "enable_ir": 1}}
                """));

            Assert.NotNull(remainder);
            Assert.Contains("unmodeled_fake_key", remainder);
            Assert.DoesNotContain("exposure_control", remainder);
            Assert.DoesNotContain("motion_snooze_profile", remainder);
            Assert.DoesNotContain("enable_ir", remainder);
        }
    }
}
