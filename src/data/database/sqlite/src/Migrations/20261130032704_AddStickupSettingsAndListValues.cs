using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddStickupSettingsAndListValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AlwaysOnDurationSecs",
                table: "RingDeviceFloodlightSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RingDeviceSettingListValues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceSettingListValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceSettingListValues_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceStickupSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ActiveMotionFilter = table.Column<string>(type: "TEXT", nullable: true),
                    DataCollectionEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    DevicePlacementInfo = table.Column<string>(type: "TEXT", nullable: true),
                    EnableAudio = table.Column<bool>(type: "INTEGER", nullable: true),
                    EnableIr = table.Column<int>(type: "INTEGER", nullable: true),
                    EnableIrLed = table.Column<bool>(type: "INTEGER", nullable: true),
                    EnablePirValidation = table.Column<bool>(type: "INTEGER", nullable: true),
                    EnableRlmd = table.Column<bool>(type: "INTEGER", nullable: true),
                    IrLedBrightness = table.Column<int>(type: "INTEGER", nullable: true),
                    LumaLightThreshold = table.Column<int>(type: "INTEGER", nullable: true),
                    LumaNightThreshold = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxResolutionMode = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxResolutionModeEligible = table.Column<bool>(type: "INTEGER", nullable: true),
                    MicVolume = table.Column<int>(type: "INTEGER", nullable: true),
                    MotionSnoozePrivacyTimeout = table.Column<int>(type: "INTEGER", nullable: true),
                    NightMode = table.Column<bool>(type: "INTEGER", nullable: true),
                    PowerMode = table.Column<string>(type: "TEXT", nullable: true),
                    PrerollEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    RlmdDistance = table.Column<int>(type: "INTEGER", nullable: true),
                    Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    StreamProfile = table.Column<string>(type: "TEXT", nullable: true),
                    StreamSetting = table.Column<int>(type: "INTEGER", nullable: true),
                    VoicePowered = table.Column<int>(type: "INTEGER", nullable: true),
                    Lite24x7FrequencySecsPowered = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceStickupSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceStickupSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceSettingListValues_DeviceId",
                table: "RingDeviceSettingListValues",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceStickupSettings_DeviceId",
                table: "RingDeviceStickupSettings",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceSettingListValues");

            migrationBuilder.DropTable(
                name: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "AlwaysOnDurationSecs",
                table: "RingDeviceFloodlightSettings");
        }
    }
}
