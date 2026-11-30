using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthStatusColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActiveBattery",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "AlertRssi",
                table: "RingDeviceHealthExtras",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BatteryLevel",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CameraLocationIndoor",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FacingWindow",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NightModeStatus",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrivacyCoverEnabled",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RingCamLightInstalled",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RingCamSetupFlow",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RssiRiskLevel",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SecondBatteryPercentage",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "SecondBatteryTempRaw",
                table: "RingDeviceHealthExtras",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "SecondBatteryVoltage",
                table: "RingDeviceHealthExtras",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChargeFault",
                table: "DeviceReportedBatteries",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActiveBattery",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "AlertRssi",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "BatteryLevel",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "CameraLocationIndoor",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "FacingWindow",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "NightModeStatus",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "PrivacyCoverEnabled",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "RingCamLightInstalled",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "RingCamSetupFlow",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "RssiRiskLevel",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "SecondBatteryPercentage",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "SecondBatteryTempRaw",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "SecondBatteryVoltage",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "ChargeFault",
                table: "DeviceReportedBatteries");
        }
    }
}
