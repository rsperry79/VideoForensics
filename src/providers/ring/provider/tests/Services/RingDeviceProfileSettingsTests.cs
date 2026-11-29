using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// The device settings "profiles" block holds two copies of the per-power-mode settings (full_power and low_power).
    /// Each value gets its own column so the two modes can be compared; empty objects are not data.
    /// </summary>
    public class RingDeviceProfileSettingsTests
    {
        private const string Profiles =
            "{\"profiles\":{" +
            "\"full_power\":{\"light_snooze_settings\":{\"duration\":0}," +
            "\"motion_settings\":{\"advanced_motion_detection_enabled\":false,\"advanced_motion_detection_human_only_mode\":false," +
            "\"advanced_motion_detection_loitering_mode\":false,\"advanced_motion_glance_enabled\":false,\"advanced_motion_recording_human_mode\":false}," +
            "\"pir_settings\":{\"sensitivity_1\":0,\"sensitivity_2\":0,\"sensitivity_3\":0,\"zone_enable\":0,\"zone_mask\":0}," +
            "\"server_settings\":{\"ring_media_server_enabled\":true},\"stream_settings\":{\"active_streaming_profile\":\"rms\"}," +
            "\"video_settings\":{\"aspect_ratio\":\"16:9\"}}," +
            "\"low_power\":{\"light_snooze_settings\":{\"duration\":5},\"pir_settings\":{\"zone_mask\":3}}}}";

        [Fact]
        public void RingDeviceSettingsParser_FullPowerProfile_MapsEachValueToItsColumn()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Profiles)!;

            RingDeviceSettings r = RingDeviceSettingsParser.Parse(true, fields, null).Ring!;

            Assert.Equal(0, r.FullPowerLightSnoozeDuration);
            Assert.False(r.FullPowerAdvancedMotionDetectionEnabled);
            Assert.False(r.FullPowerAdvancedMotionDetectionHumanOnlyMode);
            Assert.False(r.FullPowerAdvancedMotionDetectionLoiteringMode);
            Assert.False(r.FullPowerAdvancedMotionGlanceEnabled);
            Assert.False(r.FullPowerAdvancedMotionRecordingHumanMode);
            Assert.Equal(0, r.FullPowerPirSensitivity1);
            Assert.Equal(0, r.FullPowerPirZoneMask);
            Assert.True(r.FullPowerRingMediaServerEnabled);
            Assert.Equal("rms", r.FullPowerActiveStreamingProfile);
            Assert.Equal("16:9", r.FullPowerAspectRatio);
        }

        [Fact]
        public void RingDeviceSettingsParser_LowPowerProfile_IsStoredSeparatelyFromFullPower()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Profiles)!;

            RingDeviceSettings r = RingDeviceSettingsParser.Parse(true, fields, null).Ring!;

            Assert.Equal(5, r.LowPowerLightSnoozeDuration);
            Assert.Equal(3, r.LowPowerPirZoneMask);
            Assert.Null(r.LowPowerAspectRatio);
        }
    }
}
