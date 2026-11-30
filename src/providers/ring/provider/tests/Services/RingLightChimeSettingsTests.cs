using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Stickup light and light schedule keys, stickup video keys that had no column, and chime night light, network and audio keys that had no column.
    /// The stickup light_settings object keeps the keys it does not model, and the parser reads them with the other stickup keys.
    /// </summary>
    public class RingLightChimeSettingsTests
    {
        private const string Stickup =
            "{\"light_settings\":{\"always_on_duration\":0,\"always_on_duration_secs\":5,\"duration\":30}," +
            "\"light_schedule_settings\":{\"start_hour\":18,\"start_minute\":30,\"end_hour\":6,\"end_minute\":15}," +
            "\"video_settings\":{\"abr_nack_disabled\":true,\"birton\":false,\"continuous_recording_enabled\":true," +
            "\"encryption_policy_update_timestamp\":1700000000000,\"incompatible_client_attempted\":false,\"pcu_pausing_disabled\":true," +
            "\"red_led_indicator\":2,\"rotate_180_deg\":true,\"twenty_four_seven_lite_enabled\":false}}";

        private const string Chime =
            "{\"night_light_settings\":{\"duration\":60,\"flashing\":true,\"light_level\":3,\"light_sensor_enabled\":false," +
            "\"luma_light_threshold\":120,\"schedule_enabled\":true,\"start_time\":\"20:00\",\"stop_time\":\"07:00\"}," +
            "\"network_settings\":{\"multi_net_pref\":1}," +
            "\"order_audio_id\":\"order-1\",\"order_audio_user_id\":\"user-1\",\"tip_audio_id\":\"tip-1\",\"tip_audio_user_id\":\"user-2\"}";

        [Fact]
        public void RingDeviceSettingsParser_StickupLightKeys_MapToTheLightGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Stickup)!;

            RingDeviceSettingGroupRows groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            var light = groups.Light!;
            Assert.Equal(0, light.AlwaysOnDuration);
            Assert.Equal(5, light.AlwaysOnDurationSecs);
            Assert.Equal(30, light.Duration);
            Assert.Equal(18, light.StartHour);
            Assert.Equal(30, light.StartMinute);
            Assert.Equal(6, light.EndHour);
            Assert.Equal(15, light.EndMinute);
        }

        [Fact]
        public void RingDeviceSettingsParser_StickupVideoKeys_MapToTheVideoGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Stickup)!;

            RingDeviceVideoSettings video = RingDeviceSettingsParser.Parse(true, fields, null).Groups!.Video!;

            Assert.True(video.AbrNackDisabled);
            Assert.False(video.Birton);
            Assert.True(video.ContinuousRecordingEnabled);
            Assert.Equal(1700000000000, video.EncryptionPolicyUpdateTimestamp);
            Assert.False(video.IncompatibleClientAttempted);
            Assert.True(video.PcuPausingDisabled);
            Assert.Equal(2, video.RedLedIndicator);
            Assert.True(video.Rotate180Deg);
            Assert.False(video.TwentyFourSevenLiteEnabled);
        }

        [Fact]
        public void RingDeviceSettingsParser_ChimeKeys_MapToTheChimeGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Chime)!;

            RingDeviceSettingGroupRows groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            var chime = groups.Chime!;
            Assert.Equal(60, chime.NightLightDuration);
            Assert.True(chime.NightLightFlashing);
            Assert.Equal(3, chime.NightLightLightLevel);
            Assert.False(chime.NightLightLightSensorEnabled);
            Assert.Equal(120, chime.NightLightLumaLightThreshold);
            Assert.True(chime.NightLightScheduleEnabled);
            Assert.Equal("20:00", chime.NightLightStartTime);
            Assert.Equal("07:00", chime.NightLightStopTime);
            Assert.Equal(1, chime.NetworkMultiNetPref);
            Assert.Equal("order-1", chime.OrderAudioId);
            Assert.Equal("user-1", chime.OrderAudioUserId);
            Assert.Equal("tip-1", chime.TipAudioId);
            Assert.Equal("user-2", chime.TipAudioUserId);
        }

        [Fact]
        public void LightSettings_KeepsKeysItDoesNotModel()
        {
            var light = JsonSerializer.Deserialize<LightSettings>("{\"brightness\":7,\"always_on_duration\":0}")!;

            Assert.Equal(7, light.Brightness);
            Assert.True(light.AdditionalFields!.ContainsKey("always_on_duration"));
        }
    }
}
