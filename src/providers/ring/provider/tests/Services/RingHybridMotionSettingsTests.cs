using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Stickup cam settings.hybrid_motion_zones keys that are not zone1..3 (object settings, PIR zone sensitivities and the motion flags) had no column.
    /// The typed hybrid zones object keeps the keys it does not model, and the parser reads them into the hybrid row, which is its own table.
    /// </summary>
    public class RingHybridMotionSettingsTests
    {
        private const string Hybrid =
            "{\"hybrid_motion_zones\":{\"active_motion_filter\":\"human\",\"advanced_motion_zones_enabled\":true,\"advanced_motion_zones_type\":\"custom\"," +
            "\"advanced_object_settings\":{\"human_detection_confidence\":{\"day\":0.4,\"night\":0.7},\"motion_zone_overlap\":{\"day\":0.3,\"night\":0.2}," +
            "\"object_size_maximum\":{\"day\":70,\"night\":60},\"object_size_minimum\":{\"day\":4,\"night\":3},\"object_time_overlap\":{\"day\":1,\"night\":2}}," +
            "\"advanced_pir_motion_zones\":{\"zone1_sensitivity\":3,\"zone6_sensitivity\":6}," +
            "\"enable_audio\":true,\"enable_ir\":1,\"enable_pir_validation\":false,\"enable_rlmd\":true," +
            "\"motion_snooze_privacy_timeout\":15,\"rlmd_distance\":-2,\"sensitivity\":8," +
            "\"zone1\":{\"name\":\"Porch\",\"state\":1}}}";

        [Fact]
        public void RingDeviceSettingsParser_HybridMotionKeys_MapToTheHybridGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Hybrid)!;

            RingDeviceSettingGroupRows groups = RingDeviceSettingsParser.Parse(true, fields, null).Groups!;

            var h = groups.Hybrid!;
            Assert.Equal("human", h.ActiveMotionFilter);
            Assert.True(h.AdvancedMotionZonesEnabled);
            Assert.Equal("custom", h.AdvancedMotionZonesType);
            Assert.Equal(0.4, h.HumanDetectionConfidenceDay);
            Assert.Equal(0.7, h.HumanDetectionConfidenceNight);
            Assert.Equal(0.3, h.MotionZoneOverlapDay);
            Assert.Equal(0.2, h.MotionZoneOverlapNight);
            Assert.Equal(70, h.ObjectSizeMaximumDay);
            Assert.Equal(60, h.ObjectSizeMaximumNight);
            Assert.Equal(4, h.ObjectSizeMinimumDay);
            Assert.Equal(3, h.ObjectSizeMinimumNight);
            Assert.Equal(1, h.ObjectTimeOverlapDay);
            Assert.Equal(2, h.ObjectTimeOverlapNight);
            Assert.Equal(3, h.AdvancedPirMotionZonesZone1Sensitivity);
            Assert.Equal(6, h.AdvancedPirMotionZonesZone6Sensitivity);
            Assert.Null(h.AdvancedPirMotionZonesZone2Sensitivity);
            Assert.True(h.EnableAudio);
            Assert.Equal(1, h.EnableIr);
            Assert.False(h.EnablePirValidation);
            Assert.True(h.EnableRlmd);
            Assert.Equal(15, h.MotionSnoozePrivacyTimeout);
            Assert.Equal(-2, h.RlmdDistance);
            Assert.Equal(8, h.Sensitivity);
        }

        [Fact]
        public void StickupCamSettings_HybridMotionZones_KeepsKeysItDoesNotModel()
        {
            var settings = JsonSerializer.Deserialize<StickupCamSettings>("{" + Hybrid.Substring(1, Hybrid.Length - 2) + "}")!;

            Assert.NotNull(settings.HybridMotionZones!.AdditionalFields);
            Assert.True(settings.HybridMotionZones.AdditionalFields!.ContainsKey("enable_audio"));
            Assert.False(settings.HybridMotionZones.AdditionalFields.ContainsKey("zone1"));
        }
    }
}
