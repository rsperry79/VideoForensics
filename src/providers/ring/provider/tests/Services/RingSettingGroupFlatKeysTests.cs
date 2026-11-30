using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Flat keys in the device settings groups (backend, client device, motion, general, snapshot, stream, vod) that had no
    /// column. Each one is read into its group's row.
    /// </summary>
    public class RingSettingGroupFlatKeysTests
    {
        private const string Settings =
            "{\"backend_settings\":{\"flick_elim_recommended_mode\":1,\"package_warning_enabled\":false," +
            "\"smart_media_descriptions_long_enabled\":false,\"user_specified_recording_24x7_ttl\":14}," +
            "\"client_device_settings\":{\"live_view_pip_mode\":\"preroll\",\"animal_detection_eligible\":false}," +
            "\"motion_settings\":{\"enable_ir_led\":true,\"ir_led_settings\":3,\"rlmd_distance\":-1}," +
            "\"general_settings\":{\"power_mode\":\"battery\",\"reboot_period_days\":80,\"night_mode\":false}," +
            "\"snapshot_settings\":{\"frequency_secs_powered\":3600}," +
            "\"stream_settings\":{\"setting\":0}," +
            "\"vod_settings\":{\"prepare_timeout_ms\":9999}}";

        [Fact]
        public void RingDeviceSettingsParser_FlatGroupKeys_MapToTheirGroupRows()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Settings)!;

            var groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            Assert.Equal(1, groups.Backend!.FlickElimRecommendedMode);
            Assert.False(groups.Backend.PackageWarningEnabled);
            Assert.Equal(14, groups.Backend.UserSpecifiedRecording24x7Ttl);
            Assert.Equal("preroll", groups.ClientDevice!.LivePipMode);
            Assert.False(groups.ClientDevice.AnimalDetectionEligible);
            Assert.True(groups.Motion!.EnableIrLed);
            Assert.Equal(3, groups.Motion.IrLedSettings);
            Assert.Equal(-1, groups.Motion.RlmdDistance);
            Assert.Equal("battery", groups.General!.PowerMode);
            Assert.Equal(80, groups.General.RebootPeriodDays);
            Assert.False(groups.General.NightMode);
            Assert.Equal(3600, groups.Snapshot!.FrequencySecsPowered);
            Assert.Equal(0, groups.Stream!.Setting);
            Assert.Equal(9999, groups.Vod!.PrepareTimeoutMs);
        }
    }
}
