using System.Text.Json;

using VideoForensics.Providers.Ring.Entities;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests
{
    /// <summary>
    /// zone_settings.aerial holds zones in the same shape as motion and package zones (id, name, properties, state, vertices).
    /// The zone settings object must read them so they can be stored as zone rows with Source "aerial".
    /// </summary>
    public class RingAerialZonesTests
    {
        private const string Zones =
            "{\"aerial\":[{\"id\":\"2e88a905-a6fe-4a25-a7cf-6e9afd294ecf\",\"name\":\"Default zone\",\"state\":\"enabled\"," +
            "\"properties\":{\"style\":100,\"detection_types\":[\"motion\"]},\"vertices\":[{\"x\":-5.8884,\"y\":1.5778}]}]}";

        [Fact]
        public void ZoneSettings_Aerial_ReadsZoneNameStateAndVertex()
        {
            ZoneSettings settings = JsonSerializer.Deserialize<ZoneSettings>(Zones)!;

            Assert.NotNull(settings.Aerial);
            RingZone zone = Assert.Single(settings.Aerial!);
            Assert.Equal("Default zone", zone.Name);
            Assert.Equal(1L, zone.State);
            Assert.Equal(-5.8884, zone.Vertices![0].X);
        }
    }
}
