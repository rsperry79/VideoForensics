using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddLightChimeSettingsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AbrNackDisabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Birton",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ContinuousRecordingEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "EncryptionPolicyUpdateTimestamp",
                table: "RingDeviceVideoSettings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IncompatibleClientAttempted",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PcuPausingDisabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RedLedIndicator",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Rotate180Deg",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TwentyFourSevenLiteEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RingDeviceChimeSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NightLightDuration = table.Column<int>(type: "INTEGER", nullable: true),
                    NightLightFlashing = table.Column<bool>(type: "INTEGER", nullable: true),
                    NightLightLightLevel = table.Column<int>(type: "INTEGER", nullable: true),
                    NightLightLightSensorEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    NightLightLumaLightThreshold = table.Column<int>(type: "INTEGER", nullable: true),
                    NightLightScheduleEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    NightLightStartTime = table.Column<string>(type: "TEXT", nullable: true),
                    NightLightStopTime = table.Column<string>(type: "TEXT", nullable: true),
                    NetworkMultiNetPref = table.Column<int>(type: "INTEGER", nullable: true),
                    OrderAudioId = table.Column<string>(type: "TEXT", nullable: true),
                    OrderAudioUserId = table.Column<string>(type: "TEXT", nullable: true),
                    TipAudioId = table.Column<string>(type: "TEXT", nullable: true),
                    TipAudioUserId = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceChimeSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceChimeSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceLightSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AlwaysOnDuration = table.Column<int>(type: "INTEGER", nullable: true),
                    AlwaysOnDurationSecs = table.Column<int>(type: "INTEGER", nullable: true),
                    Duration = table.Column<int>(type: "INTEGER", nullable: true),
                    StartHour = table.Column<int>(type: "INTEGER", nullable: true),
                    StartMinute = table.Column<int>(type: "INTEGER", nullable: true),
                    EndHour = table.Column<int>(type: "INTEGER", nullable: true),
                    EndMinute = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceLightSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceLightSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceChimeSettings_DeviceId",
                table: "RingDeviceChimeSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceLightSettings_DeviceId",
                table: "RingDeviceLightSettings",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceChimeSettings");

            migrationBuilder.DropTable(
                name: "RingDeviceLightSettings");

            migrationBuilder.DropColumn(
                name: "AbrNackDisabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "Birton",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "ContinuousRecordingEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "EncryptionPolicyUpdateTimestamp",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "IncompatibleClientAttempted",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "PcuPausingDisabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "RedLedIndicator",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "Rotate180Deg",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "TwentyFourSevenLiteEnabled",
                table: "RingDeviceVideoSettings");
        }
    }
}
