using System.Text.Json;

using VideoForensics.Providers.Ring.Entities;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests
{
    /// <summary>
    /// Stickup cams send hybrid_motion_zones.zone1..zone3 with the same shape as advanced_motion_zones (name, state, vertex1..8).
    /// The settings object must read them so they can be stored with the advanced zones.
    /// </summary>
    public class RingHybridMotionZonesTests
    {
        private const string Settings =
            "{\"hybrid_motion_zones\":{\"active_motion_filter\":1,\"zone1\":{\"name\":\"Default Zone\",\"state\":2,\"vertex1\":{\"x\":0.05,\"y\":0.05}}}}";

        [Fact]
        public void StickupCamSettings_HybridMotionZones_ReadsZoneNameAndState()
        {
            StickupCamSettings settings = JsonSerializer.Deserialize<StickupCamSettings>(Settings)!;

            Assert.NotNull(settings.HybridMotionZones);
            Assert.Equal("Default Zone", settings.HybridMotionZones!.Zone1.Name);
            Assert.Equal(2L, settings.HybridMotionZones.Zone1.State);
        }
    }
}
