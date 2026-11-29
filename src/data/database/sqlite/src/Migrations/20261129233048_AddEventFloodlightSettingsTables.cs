using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddEventFloodlightSettingsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RingDeviceEventSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AlarmBatteryPoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    AlarmLinePoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    DingBatteryPoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    DingLinePoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    KeyAccessMaxDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    MotionBatteryPoweredMaxDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    MotionLinePoweredMaxDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    MotionMinDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    OnDemandLinkedBatteryPoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    OnDemandLinkedLinePoweredDurationS = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceEventSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceEventSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceFloodlightSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AdaptiveLightsBrightnessEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    AlwaysOn = table.Column<bool>(type: "INTEGER", nullable: true),
                    Duration = table.Column<int>(type: "INTEGER", nullable: true),
                    EnableRelay = table.Column<bool>(type: "INTEGER", nullable: true),
                    Priority = table.Column<int>(type: "INTEGER", nullable: true),
                    ScheduledEndTime = table.Column<string>(type: "TEXT", nullable: true),
                    ScheduledStartTime = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceFloodlightSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceFloodlightSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceEventSettings_DeviceId",
                table: "RingDeviceEventSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceFloodlightSettings_DeviceId",
                table: "RingDeviceFloodlightSettings",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceEventSettings");

            migrationBuilder.DropTable(
                name: "RingDeviceFloodlightSettings");
        }
    }
}
