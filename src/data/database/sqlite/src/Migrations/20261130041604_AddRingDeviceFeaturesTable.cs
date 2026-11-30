using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddRingDeviceFeaturesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RingDeviceFeatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AdvancedMotionEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    LivePipMode = table.Column<string>(type: "TEXT", nullable: true),
                    MotionStopEdgeEligible = table.Column<bool>(type: "INTEGER", nullable: true),
                    NightVisionEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    PeopleOnlyEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    PtzSetupComplete = table.Column<bool>(type: "INTEGER", nullable: true),
                    ShadowCorrectionEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    ShowRadarData = table.Column<bool>(type: "INTEGER", nullable: true),
                    UnusualAlertLearningState = table.Column<string>(type: "TEXT", nullable: true),
                    ChimeAutoDetectCapable = table.Column<bool>(type: "INTEGER", nullable: true),
                    PackageWarningActivationEligible = table.Column<bool>(type: "INTEGER", nullable: true),
                    PackageWarningActive = table.Column<bool>(type: "INTEGER", nullable: true),
                    PackageWarningAutomationEligible = table.Column<bool>(type: "INTEGER", nullable: true),
                    PackageWarningEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    PackageWarningExpiresAt = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceFeatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceFeatures_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceFeatures_DeviceId",
                table: "RingDeviceFeatures",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceFeatures");
        }
    }
}
