using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// The event_settings durations (alarm, ding, key access, motion, on demand linked) and the floodlight_settings keys had no column. Each one is read
    /// into the event or floodlight group row. Floodlight brightness and event on_demand max stay in their existing columns.
    /// </summary>
    public class RingEventFloodlightSettingsTests
    {
        private const string Settings =
            "{\"event_settings\":{" +
            "\"alarm\":{\"battery_powered_duration_s\":30,\"line_powered_duration_s\":45}," +
            "\"ding\":{\"battery_powered_duration_s\":10,\"line_powered_duration_s\":12}," +
            "\"key_access\":{\"max_duration_s\":120}," +
            "\"motion\":{\"battery_powered_max_duration_s\":180,\"line_powered_max_duration_s\":240,\"min_duration_s\":5}," +
            "\"on_demand_linked\":{\"battery_powered_duration_s\":60,\"line_powered_duration_s\":90}}," +
            "\"floodlight_settings\":{\"adaptive_lights_brightness_enabled\":true,\"always_on\":true,\"duration\":300," +
            "\"enable_relay\":false,\"priority\":2,\"scheduled_end_time\":\"06:00\",\"scheduled_start_time\":\"18:00\"}}";

        [Fact]
        public void RingDeviceSettingsParser_EventDurations_MapToTheEventGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Settings)!;

            var groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            Assert.Equal(30, groups.Event!.AlarmBatteryPoweredDurationS);
            Assert.Equal(45, groups.Event.AlarmLinePoweredDurationS);
            Assert.Equal(10, groups.Event.DingBatteryPoweredDurationS);
            Assert.Equal(12, groups.Event.DingLinePoweredDurationS);
            Assert.Equal(120, groups.Event.KeyAccessMaxDurationS);
            Assert.Equal(180, groups.Event.MotionBatteryPoweredMaxDurationS);
            Assert.Equal(240, groups.Event.MotionLinePoweredMaxDurationS);
            Assert.Equal(5, groups.Event.MotionMinDurationS);
            Assert.Equal(60, groups.Event.OnDemandLinkedBatteryPoweredDurationS);
            Assert.Equal(90, groups.Event.OnDemandLinkedLinePoweredDurationS);
        }

        [Fact]
        public void RingDeviceSettingsParser_FloodlightKeys_MapToTheFloodlightGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Settings)!;

            var groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            Assert.True(groups.Floodlight!.AdaptiveLightsBrightnessEnabled);
            Assert.True(groups.Floodlight.AlwaysOn);
            Assert.Equal(300, groups.Floodlight.Duration);
            Assert.False(groups.Floodlight.EnableRelay);
            Assert.Equal(2, groups.Floodlight.Priority);
            Assert.Equal("06:00", groups.Floodlight.ScheduledEndTime);
            Assert.Equal("18:00", groups.Floodlight.ScheduledStartTime);
        }
    }
}
