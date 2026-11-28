using System.Text.Json;

using VideoForensics.Providers.Ring.Entities;

using Xunit;

namespace VideoForensics.Providers.Ring.Common.Tests
{
    public class PtzConnectedShapeTests
    {
        // Ring sends ptz_connected in a shape that is not a boolean. The health block must still parse, or the device list fails.
        [Fact]
        public void DeviceHealth_NonBooleanPtzConnected_Deserializes()
        {
            const string json = "{\"ptz_connected\":{\"state\":\"connected\"}}";

            DeviceHealth health = JsonSerializer.Deserialize<DeviceHealth>(json)!;

            Assert.Null(health.PtzConnected);
        }
    }
}
