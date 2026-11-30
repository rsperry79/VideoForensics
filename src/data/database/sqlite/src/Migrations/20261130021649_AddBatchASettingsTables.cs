using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddBatchASettingsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AudioEnableLiveViewAudioOverride24x7",
                table: "RingDeviceMiscSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KeepAlive",
                table: "RingDeviceMiscSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LightSnoozeAlwaysOn",
                table: "RingDeviceMiscSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VolumeVoicePowered",
                table: "RingDeviceMiscSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DetectionTypesAnimalAction",
                table: "RingDeviceCvSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MotionAwarenessEnabled",
                table: "RingDeviceCvSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ProtocolTypesHybridEnabled",
                table: "RingDeviceCvSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProtocolTypesHybridObservationPeriodMs",
                table: "RingDeviceCvSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActiveMotionFilter",
                table: "RingDeviceAdvancedMotionSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "HumanDetectionConfidenceDay",
                table: "RingDeviceAdvancedMotionSettings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "HumanDetectionConfidenceNight",
                table: "RingDeviceAdvancedMotionSettings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MotionZoneOverlapDay",
                table: "RingDeviceAdvancedMotionSettings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MotionZoneOverlapNight",
                table: "RingDeviceAdvancedMotionSettings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectSizeMaximumDay",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectSizeMaximumNight",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectSizeMinimumDay",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectSizeMinimumNight",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectTimeOverlapDay",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ObjectTimeOverlapNight",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Sensitivity",
                table: "RingDeviceAdvancedMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RingDeviceNetworkSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MaxDtimCount = table.Column<int>(type: "INTEGER", nullable: true),
                    TargetWifiSleepTime = table.Column<int>(type: "INTEGER", nullable: true),
                    WifiDebugFlag = table.Column<bool>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceNetworkSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceNetworkSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDevicePtzSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Mode = table.Column<string>(type: "TEXT", nullable: true),
                    AutoScanPauseMs = table.Column<int>(type: "INTEGER", nullable: true),
                    AutoScanStepSize = table.Column<int>(type: "INTEGER", nullable: true),
                    PanMovementMaxAcceleration = table.Column<int>(type: "INTEGER", nullable: true),
                    PanMovementMaxSpeed = table.Column<int>(type: "INTEGER", nullable: true),
                    PanMovementStepSize = table.Column<int>(type: "INTEGER", nullable: true),
                    PanPositionsDefault = table.Column<int>(type: "INTEGER", nullable: true),
                    PanPositionsMax = table.Column<int>(type: "INTEGER", nullable: true),
                    PanPositionsMin = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltMovementMaxAcceleration = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltMovementMaxSpeed = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltMovementStepSize = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltPositionsDefault = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltPositionsMax = table.Column<int>(type: "INTEGER", nullable: true),
                    TiltPositionsMin = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDevicePtzSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDevicePtzSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceRadarSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AutoMotionSensitivityEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    BevRtpEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    BezFeatureEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    BezFilteringEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    BirdsEyeViewEnabled = table.Column<bool>(type: "INTEGER", nullable: true),
                    InstallationHeight = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceRadarSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceRadarSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceRoamingSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BeaconMissThreshold = table.Column<int>(type: "INTEGER", nullable: true),
                    MaxDailyMultiChannelRoamCount = table.Column<int>(type: "INTEGER", nullable: true),
                    RssiDelta = table.Column<int>(type: "INTEGER", nullable: true),
                    RssiThreshold = table.Column<int>(type: "INTEGER", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceRoamingSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceRoamingSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RingDeviceSheilaSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    DeviceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KeepAliveSheilaHost = table.Column<string>(type: "TEXT", nullable: true),
                    KeepAliveSheilaSecurityFqdn = table.Column<string>(type: "TEXT", nullable: true),
                    LiteSheilaHost = table.Column<string>(type: "TEXT", nullable: true),
                    LiteSheilaSecurityFqdn = table.Column<string>(type: "TEXT", nullable: true),
                    OfflineModuleHost = table.Column<string>(type: "TEXT", nullable: true),
                    OfflineModuleSecurityFqdn = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RingDeviceSheilaSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RingDeviceSheilaSettings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceNetworkSettings_DeviceId",
                table: "RingDeviceNetworkSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDevicePtzSettings_DeviceId",
                table: "RingDevicePtzSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceRadarSettings_DeviceId",
                table: "RingDeviceRadarSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceRoamingSettings_DeviceId",
                table: "RingDeviceRoamingSettings",
                column: "DeviceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RingDeviceSheilaSettings_DeviceId",
                table: "RingDeviceSheilaSettings",
                column: "DeviceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RingDeviceNetworkSettings");

            migrationBuilder.DropTable(
                name: "RingDevicePtzSettings");

            migrationBuilder.DropTable(
                name: "RingDeviceRadarSettings");

            migrationBuilder.DropTable(
                name: "RingDeviceRoamingSettings");

            migrationBuilder.DropTable(
                name: "RingDeviceSheilaSettings");

            migrationBuilder.DropColumn(
                name: "AudioEnableLiveViewAudioOverride24x7",
                table: "RingDeviceMiscSettings");

            migrationBuilder.DropColumn(
                name: "KeepAlive",
                table: "RingDeviceMiscSettings");

            migrationBuilder.DropColumn(
                name: "LightSnoozeAlwaysOn",
                table: "RingDeviceMiscSettings");

            migrationBuilder.DropColumn(
                name: "VolumeVoicePowered",
                table: "RingDeviceMiscSettings");

            migrationBuilder.DropColumn(
                name: "DetectionTypesAnimalAction",
                table: "RingDeviceCvSettings");

            migrationBuilder.DropColumn(
                name: "MotionAwarenessEnabled",
                table: "RingDeviceCvSettings");

            migrationBuilder.DropColumn(
                name: "ProtocolTypesHybridEnabled",
                table: "RingDeviceCvSettings");

            migrationBuilder.DropColumn(
                name: "ProtocolTypesHybridObservationPeriodMs",
                table: "RingDeviceCvSettings");

            migrationBuilder.DropColumn(
                name: "ActiveMotionFilter",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "HumanDetectionConfidenceDay",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "HumanDetectionConfidenceNight",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "MotionZoneOverlapDay",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "MotionZoneOverlapNight",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectSizeMaximumDay",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectSizeMaximumNight",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectSizeMinimumDay",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectSizeMinimumNight",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectTimeOverlapDay",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "ObjectTimeOverlapNight",
                table: "RingDeviceAdvancedMotionSettings");

            migrationBuilder.DropColumn(
                name: "Sensitivity",
                table: "RingDeviceAdvancedMotionSettings");
        }
    }
}
