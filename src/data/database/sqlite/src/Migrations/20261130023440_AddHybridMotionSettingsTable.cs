using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddHybridMotionSettingsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RingDeviceHybridMotionSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ActiveMotionFilter = table.Column<string>(type: "TEXT", nullable: true),
                    AdvancedMotionZonesEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    AdvancedMotionZonesType = table.Column<string>(type: "TEXT", nullable: true),
                    HumanDetectionConfidenceDay = table.Column<double>(type: "REAL", nullable: true),
                    HumanDetectionConfidenceNight = table.Column<double>(type: "REAL", nullable: true),
                    MotionZoneOverlapDay = table.Column<double>(type: "REAL", nullable: true),
                    MotionZoneOverlapNight = table.Column<double>(type: "REAL", nullable: true),
                    ObjectSizeMaximumDay = table.Column<int>(type: "INTEGER", nullable: true),
                    ObjectSizeMaximumNight = table.Column<int>(type: "INTEGER", nullable: true),
                    ObjectSizeMinimumDay = table.Column<int>(type: "INTEGER", nullable: true),
                    ObjectSizeMinimumNight = table.Column<int>(type: "INTEGER", nullable: true),
                    ObjectTimeOverlapDay = table.Column<int>(type: "INTEGER", nullable: true),
                    ObjectTimeOverlapNight = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone1Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone2Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone3Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone4Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone5Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    AdvancedPirMotionZonesZone6Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    EnableAudio = table.Column<bool>(type: "INTEGER", nullable: true),
                    EnableIr = table.Column<int>(type: "INTEGER", nullable: true),
                    EnablePirValidation = table.Column<bool>(type: "INTEGER", nullable: true),
                    EnableRlmd = table.Column<bool>(type: "INTEGER", nullable: true),
                    MotionSnoozePrivacyTimeout = table.Column<int>(type: "INTEGER", nullable: true),
                    RlmdDistance = table.Column<int>(type: "INTEGER", nullable: true),
                    Sensitivity = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceHybridMotionSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceHybridMotionSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceHybridMotionSettings_DeviceId",
                table: "RingDeviceHybridMotionSettings",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceHybridMotionSettings");
        }
    }
}
