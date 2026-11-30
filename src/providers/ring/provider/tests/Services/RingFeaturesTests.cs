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
    /// The device features object keeps the keys its model does not name (stickup cam motion and light features, unusual alert learning, and doorbot
    /// chime auto detect and package warning). The parser reads them from the nested features object into the features row, and the package warning
    /// reasons into the list rows.
    /// </summary>
    public class RingFeaturesTests
    {
        private const string Features =
            "{\"features\":{\"advanced_motion_enabled\":true,\"live_view_pip_mode\":\"preroll\",\"motion_stop_edge_eligible\":false," +
            "\"night_vision_enabled\":true,\"people_only_enabled\":false,\"ptz_setup_complete\":true,\"shadow_correction_enabled\":true," +
            "\"show_radar_data\":false,\"unusual_alert\":{\"learning\":{\"state\":\"learning\"}},\"chime_auto_detect_capable\":true," +
            "\"chime_settings\":{\"auto_detect\":{}}," +
            "\"package_warning\":{\"activation_eligible\":true,\"activation_ineligibility_reasons\":[\"unsupported_language\"],\"active\":false," +
            "\"automation_eligible\":true,\"enabled\":true,\"expires_at\":\"2027-01-01T00:00:00Z\"}}}";

        [Fact]
        public void RingDeviceSettingsParser_FeatureKeys_MapToTheFeaturesRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Features)!;

            RingDeviceFeatures f = RingDeviceSettingsParser.Parse(true, fields, null).Groups!.Features!;

            Assert.True(f.AdvancedMotionEnabled);
            Assert.Equal("preroll", f.LivePipMode);
            Assert.False(f.MotionStopEdgeEligible);
            Assert.True(f.NightVisionEnabled);
            Assert.False(f.PeopleOnlyEnabled);
            Assert.True(f.PtzSetupComplete);
            Assert.True(f.ShadowCorrectionEnabled);
            Assert.False(f.ShowRadarData);
            Assert.Equal("learning", f.UnusualAlertLearningState);
            Assert.True(f.ChimeAutoDetectCapable);
            Assert.True(f.PackageWarningActivationEligible);
            Assert.False(f.PackageWarningActive);
            Assert.True(f.PackageWarningAutomationEligible);
            Assert.True(f.PackageWarningEnabled);
            Assert.Equal("2027-01-01T00:00:00Z", f.PackageWarningExpiresAt);
        }

        [Fact]
        public void RingDeviceSettingsParser_PackageWarningReasons_StoreOneListRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Features)!;

            IReadOnlyList<RingDeviceSettingListValue> rows = RingDeviceSettingsParser.Parse(true, fields, null).Groups!.ListValues!;

            RingDeviceSettingListValue row = Assert.Single(rows);
            Assert.Equal("features.package_warning.activation_ineligibility_reasons", row.Key);
            Assert.Equal("unsupported_language", row.Value);
        }

        [Fact]
        public void StickupCamFeatures_KeepsKeysItDoesNotModel()
        {
            var features = JsonSerializer.Deserialize<StickupCamFeatures>("{\"motions_enabled\":true,\"advanced_motion_enabled\":true}")!;

            Assert.True(features.MotionsEnabled);
            Assert.True(features.AdditionalFeatures.ContainsKey("advanced_motion_enabled"));
        }
    }
}
