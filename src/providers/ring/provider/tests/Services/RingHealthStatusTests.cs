using System.Collections.Generic;
using System.Text.Json;

using VideoForensics.Data.Common.Entities;
using VideoForensics.Providers.Ring.Entities;
using VideoForensics.Providers.Ring.Services;

using DeviceHealth = VideoForensics.Providers.Ring.Entities.DeviceHealth;

using Xunit;

namespace VideoForensics.Providers.Ring.Tests.Services
{
    /// <summary>
    /// Stickup cam health scalars, battery charge faults, the stickup root status keys and the chime root night light state and RSSI alert had no column.
    /// They are stored in the device health row, and the battery charge fault on each battery row.
    /// </summary>
    public class RingHealthStatusTests
    {
        private const string Health =
            "{\"active_battery\":1,\"battery_level\":76,\"privacy_cover_enabled\":true,\"rssi_risk_level\":\"low\"," +
            "\"second_battery_percentage\":97,\"second_battery_temp\":2812.0,\"second_battery_voltage\":4149.0," +
            "\"batteries\":[{\"battery_number\":1,\"battery_charge_fault\":\"none\"}]}";

        private static RingReportedHealth EmptyHealth() =>
            new(new DeviceReportedHealth(), new RingDeviceHealthExtras(), [], []);

        [Fact]
        public void DeviceHealth_NewScalars_StoreInTheHealthRow()
        {
            DeviceHealth h = JsonSerializer.Deserialize<DeviceHealth>(Health)!;

            RingReportedHealth health = RingDeviceHealthParser.Parse(h)!;

            Assert.Equal(1, health.Extras.ActiveBattery);
            Assert.Equal(76, health.Extras.BatteryLevel);
            Assert.True(health.Extras.PrivacyCoverEnabled);
            Assert.Equal("low", health.Extras.RssiRiskLevel);
            Assert.Equal(97, health.Extras.SecondBatteryPercentage);
            Assert.Equal(2812.0, health.Extras.SecondBatteryTempRaw);
            Assert.Equal(4149.0, health.Extras.SecondBatteryVoltage);
        }

        [Fact]
        public void DeviceHealth_BatteryChargeFault_StoresOnTheBatteryRow()
        {
            DeviceHealth h = JsonSerializer.Deserialize<DeviceHealth>(Health)!;

            RingReportedHealth health = RingDeviceHealthParser.Parse(h)!;

            Assert.Equal("none", Assert.Single(health.Batteries).ChargeFault);
        }

        [Fact]
        public void StickupCam_RootStatus_StoresInTheHealthRow()
        {
            StickupCam s = JsonSerializer.Deserialize<StickupCam>(
                "{\"camera_location_indoor\":true,\"facing_window\":\"north\",\"night_mode_status\":\"day\",\"ring_cam_light_installed\":true,\"ring_cam_setup_flow\":\"done\"}")!;

            RingReportedHealth? health = RingDeviceHealthParser.WithStatus(EmptyHealth(), RingDeviceHealthParser.StickupStatusFields(s), new List<string>());

            Assert.True(health!.Extras.CameraLocationIndoor);
            Assert.Equal("north", health.Extras.FacingWindow);
            Assert.Equal("day", health.Extras.NightModeStatus);
            Assert.True(health.Extras.RingCamLightInstalled);
            Assert.Equal("done", health.Extras.RingCamSetupFlow);
        }

        [Fact]
        public void Chime_RootNightLightState_StoresInTheHealthRow()
        {
            Chime c = JsonSerializer.Deserialize<Chime>("{\"night_light_state\":true}")!;

            RingReportedHealth? health = RingDeviceHealthParser.WithStatus(EmptyHealth(), RingDeviceHealthParser.ChimeStatusFields(c), new List<string>());

            Assert.True(health!.Extras.NightLightState);
        }

        [Fact]
        public void ChimeAlerts_Rssi_StoresInTheHealthRow()
        {
            ChimeAlerts a = JsonSerializer.Deserialize<ChimeAlerts>("{\"rssi\":-51.0,\"connection\":\"online\"}")!;

            RingReportedHealth? health = RingDeviceHealthParser.WithAlerts(EmptyHealth(), RingDeviceHealthParser.ChimeAlertFields(a), new List<string>());

            Assert.Equal(-51.0, health!.Extras.AlertRssi);
        }
    }
}
