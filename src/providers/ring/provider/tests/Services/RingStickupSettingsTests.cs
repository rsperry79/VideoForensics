using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Stickup cam settings keys that sit at the settings root (motion, night and light keys, stream and power) and had no column, plus the two
    /// arrays (advanced motion recording types and PIR motion zones) that are stored one row per element.
    /// </summary>
    public class RingStickupSettingsTests
    {
        private const string Stickup =
            "{\"active_motion_filter\":\"human\",\"data_collection_enabled\":true,\"enable_audio\":false,\"enable_ir\":2,\"enable_ir_led\":true," +
            "\"enable_pir_validation\":false,\"enable_rlmd\":true,\"ir_led_brightness\":4,\"luma_light_threshold\":90,\"luma_night_threshold\":40," +
            "\"max_resolution_mode\":1,\"max_resolution_mode_eligible\":true,\"mic_volume\":6,\"motion_snooze_privacy_timeout\":30,\"night_mode\":false," +
            "\"power_mode\":\"battery\",\"preroll_enabled\":true,\"rlmd_distance\":-3,\"sensitivity\":7,\"stream_profile\":\"rms\",\"stream_setting\":1," +
            "\"voice_volume_powered\":5,\"lite_24x7\":{\"frequency_secs_powered\":180}," +
            "\"floodlight_settings\":{\"always_on_duration_secs\":45}," +
            "\"advanced_motion_recording_types\":[\"human\",\"loitering\"],\"pir_motion_zones\":[1,0,1]}";

        [Fact]
        public void RingDeviceSettingsParser_StickupRootKeys_MapToTheStickupGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Stickup)!;

            RingDeviceSettingGroupRows groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            var s = groups.Stickup!;
            Assert.Equal("human", s.ActiveMotionFilter);
            Assert.True(s.DataCollectionEnabled);
            Assert.False(s.EnableAudio);
            Assert.Equal(2, s.EnableIr);
            Assert.True(s.EnableIrLed);
            Assert.False(s.EnablePirValidation);
            Assert.True(s.EnableRlmd);
            Assert.Equal(4, s.IrLedBrightness);
            Assert.Equal(90, s.LumaLightThreshold);
            Assert.Equal(40, s.LumaNightThreshold);
            Assert.Equal(1, s.MaxResolutionMode);
            Assert.True(s.MaxResolutionModeEligible);
            Assert.Equal(6, s.MicVolume);
            Assert.Equal(30, s.MotionSnoozePrivacyTimeout);
            Assert.False(s.NightMode);
            Assert.Equal("battery", s.PowerMode);
            Assert.True(s.PrerollEnabled);
            Assert.Equal(-3, s.RlmdDistance);
            Assert.Equal(7, s.Sensitivity);
            Assert.Equal("rms", s.StreamProfile);
            Assert.Equal(1, s.StreamSetting);
            Assert.Equal(5, s.VoicePowered);
            Assert.Equal(180, s.Lite24x7FrequencySecsPowered);
            Assert.Equal(45, groups.Floodlight!.AlwaysOnDurationSecs);
        }

        [Fact]
        public void RingDeviceSettingsParser_StickupArrays_StoreOneRowPerElement()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Stickup)!;

            IReadOnlyList<RingDeviceSettingListValue> rows = RingDeviceSettingsParser.Parse(true, fields, null).Groups!.ListValues!;

            Assert.Equal(5, rows.Count);
            Assert.Equal("human", rows[0].Value);
            Assert.Equal("loitering", rows[1].Value);
            Assert.Equal(1, rows[1].Position);
            Assert.Equal("pir_motion_zones", rows[2].Key);
            Assert.Equal("1", rows[2].Value);
            Assert.Equal("0", rows[3].Value);
        }
    }
}
