using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Contracts;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Stickup cam PIR sensitivity keys (pir_settings and motion_zones.pir_settings) had no column. The PIR object keeps the keys its model does not name,
    /// and the parser reads them into the stickup row.
    /// </summary>
    public class RingStickupPirSettingsTests
    {
        private const string Pir =
            "{\"pir_settings\":{\"sensitivity1\":3,\"sensitivity2\":4,\"sensitivity3\":5}," +
            "\"motion_zones\":{\"pir_settings\":{\"sensitivity1\":1,\"sensitivity2\":2,\"sensitivity3\":6,\"zone_mask\":7}}}";

        [Fact]
        public void RingDeviceSettingsParser_StickupPirKeys_MapToTheStickupGroupRow()
        {
            Dictionary<string, JsonElement> fields = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Pir)!;

            var s = RingDeviceSettingsParser.Parse(true, fields, null).Groups!.Stickup!;

            Assert.Equal(3, s.PirSensitivity1);
            Assert.Equal(4, s.PirSensitivity2);
            Assert.Equal(5, s.PirSensitivity3);
            Assert.Equal(1, s.MotionZonesPirSensitivity1);
            Assert.Equal(2, s.MotionZonesPirSensitivity2);
            Assert.Equal(6, s.MotionZonesPirSensitivity3);
            Assert.Equal(7, s.MotionZonesPirZoneMask);
        }

        [Fact]
        public void StickupCamPirSettings_KeepsKeysItDoesNotModel()
        {
            var pir = JsonSerializer.Deserialize<StickupCamPirSettings>("{\"sensitivity1\":3,\"zone_mask\":7}")!;

            Assert.Equal(3, pir.AdditionalFields!["sensitivity1"].GetInt32());
        }
    }
}
