using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// The stickup cam and doorbot alerts object (battery, OTA status, privacy cover, sidewalk connection) is stored in the device health row. The alert
    /// keys the alerts model does not name are kept on it and read by the health parser.
    /// </summary>
    public class RingAlertsHealthTests
    {
        private static RingReportedHealth EmptyHealth() =>
            new(new DeviceReportedHealth(), new RingDeviceHealthExtras(), [], []);

        [Fact]
        public void StickupAlerts_StoreInTheHealthRow()
        {
            StickupCamAlerts alerts = JsonSerializer.Deserialize<StickupCamAlerts>(
                "{\"battery\":\"ok\",\"ota_status\":\"up_to_date\",\"privacy_cover_enabled\":true,\"sidewalk_connection\":\"connected\",\"connection\":\"online\"}")!;
            var notes = new List<string>();

            RingReportedHealth? health = RingDeviceHealthParser.WithAlerts(EmptyHealth(), RingDeviceHealthParser.StickupAlertFields(alerts), notes);

            Assert.NotNull(health);
            Assert.Equal("ok", health!.Extras.AlertBattery);
            Assert.Equal("up_to_date", health.Extras.AlertOtaStatus);
            Assert.True(health.Extras.AlertPrivacyCoverEnabled);
            Assert.Equal("connected", health.Extras.AlertSidewalkConnection);
        }

        [Fact]
        public void DoorbotAlerts_StoreSidewalkConnectionInTheHealthRow()
        {
            DoorbotAlerts alerts = JsonSerializer.Deserialize<DoorbotAlerts>("{\"sidewalk_connection\":\"connected\",\"connection\":\"online\"}")!;
            var notes = new List<string>();

            RingReportedHealth? health = RingDeviceHealthParser.WithAlerts(EmptyHealth(), RingDeviceHealthParser.DoorbotAlertFields(alerts), notes);

            Assert.Equal("connected", health!.Extras.AlertSidewalkConnection);
        }

        [Fact]
        public void NoHealthRow_StaysNull()
        {
            var notes = new List<string>();

            Assert.Null(RingDeviceHealthParser.WithAlerts(null, new Dictionary<string, JsonElement>(), notes));
        }
    }
}
