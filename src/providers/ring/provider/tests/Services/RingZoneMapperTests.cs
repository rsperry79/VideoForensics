using System.Text.Json;

using VideoForensics.Core.Providers.Common.Contracts;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Maps the stickup cam hybrid motion zones and the aerial zone_settings rows. A hybrid zone is stored with Source "hybrid" beside the advanced zones; an
    /// aerial zone is stored with Source "aerial" beside the motion and package zones. A vertex Ring does not send is skipped, never stored as 0,0.
    /// </summary>
    public class RingZoneMapperTests
    {
        private const string StickupSettings =
            "{\"advanced_motion_zones\":{\"zone1\":{\"name\":\"Advanced\",\"state\":1,\"vertex1\":{\"x\":1,\"y\":2}}}," +
            "\"hybrid_motion_zones\":{\"zone1\":{\"name\":\"Hybrid\",\"state\":1,\"vertex1\":{\"x\":3,\"y\":4},\"vertex3\":{\"x\":5,\"y\":6}}," +
            "\"zone2\":{\"name\":\"Hybrid two\",\"state\":0,\"vertex1\":{\"x\":7,\"y\":8}}}}";

        private const string Aerial =
            "{\"motion\":[{\"id\":\"m-1\",\"name\":\"Motion zone\",\"state\":\"enabled\",\"properties\":{\"style\":1,\"detection_types\":[\"human\"]},\"vertices\":[{\"x\":1,\"y\":1}]}]," +
            "\"aerial\":[{\"id\":\"2e88a905-a6fe-4a25-a7cf-6e9afd294ecf\",\"name\":\"Default zone\",\"state\":\"enabled\"," +
            "\"properties\":{\"style\":100,\"detection_types\":[\"motion\"]},\"vertices\":[{\"x\":-5.8884,\"y\":1.5778}]}]}";

        private static DeviceDetailFields FieldsFor(StickupCam cam) => RingDeviceDetailsMapper.ToDeviceFields(cam);

        [Fact]
        public void StickupCam_HybridZones_AreStoredBesideTheAdvancedZones()
        {
            var cam = new StickupCam
            {
                Id = 456L,
                Settings = JsonSerializer.Deserialize<StickupCamSettings>(StickupSettings)
            };

            IReadOnlyList<AdvancedMotionZoneDetail> zones = FieldsFor(cam).AdvancedMotionZones!;

            Assert.Equal(3, zones.Count);
            AdvancedMotionZoneDetail advanced = zones.Single(z => z.Source == "advanced");
            Assert.Equal("zone1", advanced.ZoneKey);
            Assert.Equal("Advanced", advanced.Name);
            IReadOnlyList<AdvancedMotionZoneDetail> hybrid = zones.Where(z => z.Source == "hybrid").ToList();
            Assert.Equal(2, hybrid.Count);
            Assert.Equal("Hybrid", hybrid[0].Name);
            Assert.Equal(1, hybrid[0].State);
        }

        [Fact]
        public void StickupCam_HybridZoneVertices_SkipAbsentVertices()
        {
            var cam = new StickupCam
            {
                Id = 456L,
                Settings = JsonSerializer.Deserialize<StickupCamSettings>(StickupSettings)
            };

            AdvancedMotionZoneDetail hybrid = FieldsFor(cam).AdvancedMotionZones!.Single(z => z.Source == "hybrid" && z.ZoneKey == "zone1");

            Assert.Equal(2, hybrid.Vertices.Count);
            Assert.Equal(1, hybrid.Vertices[0].Position);
            Assert.Equal(3, hybrid.Vertices[0].X);
            Assert.Equal(3, hybrid.Vertices[1].Position);
            Assert.Equal(5, hybrid.Vertices[1].X);
        }

        [Fact]
        public void StickupCam_HybridZoneWithoutAdvancedZones_IsStoredOnItsOwn()
        {
            var cam = new StickupCam
            {
                Id = 456L,
                Settings = JsonSerializer.Deserialize<StickupCamSettings>(
                    "{\"hybrid_motion_zones\":{\"zone2\":{\"name\":\"Only hybrid\",\"state\":1,\"vertex1\":{\"x\":9,\"y\":9}}}}")
            };

            AdvancedMotionZoneDetail zone = Assert.Single(FieldsFor(cam).AdvancedMotionZones!);
            Assert.Equal("hybrid", zone.Source);
            Assert.Equal("zone2", zone.ZoneKey);
        }

        [Fact]
        public void StickupCam_AerialZones_AreStoredWithSourceAerial()
        {
            var cam = new StickupCam
            {
                Id = 456L,
                ZoneSettings = JsonSerializer.Deserialize<ZoneSettings>(Aerial)
            };

            IReadOnlyList<DeviceZoneDetail> zones = FieldsFor(cam).Zones!;

            Assert.Equal(["motion", "aerial"], zones.Select(z => z.Source).ToArray());
            DeviceZoneDetail aerial = zones.Single(z => z.Source == "aerial");
            Assert.Equal("Default zone", aerial.Name);
            Assert.Equal(1, aerial.State);
            Assert.Equal("100", aerial.Style);
            Assert.Equal("motion", Assert.Single(aerial.DetectionTypes));
            Assert.Equal(-5.8884, aerial.Vertices[0].X);
            Assert.Equal(1.5778, aerial.Vertices[0].Y);
        }

        [Fact]
        public void StickupCam_WithoutZoneSettings_LeavesTheZonesNull()
        {
            var cam = new StickupCam { Id = 456L };

            Assert.Null(FieldsFor(cam).Zones);
        }
    }
}
