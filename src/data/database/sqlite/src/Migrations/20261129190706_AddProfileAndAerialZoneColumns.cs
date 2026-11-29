using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileAndAerialZoneColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FullPowerActiveStreamingProfile",
                table: "RingDeviceSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerAdvancedMotionDetectionEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerAdvancedMotionDetectionHumanOnlyMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerAdvancedMotionDetectionLoiteringMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerAdvancedMotionGlanceEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerAdvancedMotionRecordingHumanMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullPowerAspectRatio",
                table: "RingDeviceSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerLightSnoozeDuration",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerPirSensitivity1",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerPirSensitivity2",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerPirSensitivity3",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerPirZoneEnable",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FullPowerPirZoneMask",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FullPowerRingMediaServerEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LowPowerActiveStreamingProfile",
                table: "RingDeviceSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerAdvancedMotionDetectionEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerAdvancedMotionDetectionHumanOnlyMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerAdvancedMotionDetectionLoiteringMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerAdvancedMotionGlanceEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerAdvancedMotionRecordingHumanMode",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LowPowerAspectRatio",
                table: "RingDeviceSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerLightSnoozeDuration",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerPirSensitivity1",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerPirSensitivity2",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerPirSensitivity3",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerPirZoneEnable",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LowPowerPirZoneMask",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LowPowerRingMediaServerEnabled",
                table: "RingDeviceSettings",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FullPowerActiveStreamingProfile",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAdvancedMotionDetectionEnabled",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAdvancedMotionDetectionHumanOnlyMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAdvancedMotionDetectionLoiteringMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAdvancedMotionGlanceEnabled",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAdvancedMotionRecordingHumanMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerAspectRatio",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerLightSnoozeDuration",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerPirSensitivity1",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerPirSensitivity2",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerPirSensitivity3",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerPirZoneEnable",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerPirZoneMask",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FullPowerRingMediaServerEnabled",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerActiveStreamingProfile",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAdvancedMotionDetectionEnabled",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAdvancedMotionDetectionHumanOnlyMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAdvancedMotionDetectionLoiteringMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAdvancedMotionGlanceEnabled",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAdvancedMotionRecordingHumanMode",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerAspectRatio",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerLightSnoozeDuration",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerPirSensitivity1",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerPirSensitivity2",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerPirSensitivity3",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerPirZoneEnable",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerPirZoneMask",
                table: "RingDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LowPowerRingMediaServerEnabled",
                table: "RingDeviceSettings");
        }
    }
}
