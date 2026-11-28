using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoSettingsTypedFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AeMask",
                table: "RingDeviceVideoSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AibeStreaming",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BrightnessPowered",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClipLength24x7Max",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClipLength24x7Min",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClipLengthMaxPowered",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CongestionControl",
                table: "RingDeviceVideoSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DstrOptimiser",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EarlyStreamStartEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableHighFps",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlickElimMode",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HevcEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IrLedBrightness",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LtrfEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxResolutionMode",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrerollEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QosPolicies",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RtpPayloadFormat",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TsvcEnabled",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VideoQualityMode",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VideoRotationAngle",
                table: "RingDeviceVideoSettings",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AeMask",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "AibeStreaming",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "BrightnessPowered",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "ClipLength24x7Max",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "ClipLength24x7Min",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "ClipLengthMaxPowered",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "CongestionControl",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "DstrOptimiser",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "EarlyStreamStartEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "EnableHighFps",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "FlickElimMode",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "HevcEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "IrLedBrightness",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "LtrfEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "MaxResolutionMode",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "PrerollEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "QosPolicies",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "RtpPayloadFormat",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "TsvcEnabled",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "VideoQualityMode",
                table: "RingDeviceVideoSettings");

            migrationBuilder.DropColumn(
                name: "VideoRotationAngle",
                table: "RingDeviceVideoSettings");
        }
    }
}
