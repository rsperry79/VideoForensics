using System.Text.Json;

using VideoForensics.Providers.Ring.Entities;

using Xunit;

namespace VideoForensics.Providers.Ring.Common.Tests
{
    public class MotionZonesShapeTests
    {
        // Ring sends motion_zones as objects, not integers. The settings must still parse, or the whole device sync fails.
        [Fact]
        public void StickupCamSettings_ObjectMotionZones_Deserialize()
        {
            const string json = "{\"motion_zones\":[{\"id\":1,\"enabled\":true}]}";

            StickupCamSettings settings = JsonSerializer.Deserialize<StickupCamSettings>(json)!;

            Assert.Null(settings.MotionZones);
        }

        [Fact]
        public void DoorbotSettings_ObjectMotionZones_Deserialize()
        {
            const string json = "{\"motion_zones\":[{\"id\":1,\"enabled\":true}]}";

            DoorbotSettings settings = JsonSerializer.Deserialize<DoorbotSettings>(json)!;

            Assert.Null(settings.MotionZones);
        }
    }
}
