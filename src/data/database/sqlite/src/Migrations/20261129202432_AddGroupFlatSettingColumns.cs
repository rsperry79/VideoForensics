using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupFlatSettingColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PrepareTimeoutMs",
                table: "RingDeviceVodSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Setting",
                table: "RingDeviceStreamSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableLimitedNetworkRichNotifications",
                table: "RingDeviceSnapshotSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FrequencySecsPowered",
                table: "RingDeviceSnapshotSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableIndoorMode",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableIrLed",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnablePirValidation",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableRlmd",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IrLedSettings",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MotionSnoozePrivacyTimeout",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PirMaskAdaptEnabled",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RlmdDistance",
                table: "RingDeviceMotionSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ActiveStreamingEventLedEnabled",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoPowerEnabled",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IfpMonitorEnabled",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LogSelectedSink",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LumaLightThreshold",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LumaNightThreshold",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NightMode",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PowerMode",
                table: "RingDeviceGeneralSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RebootPeriodDays",
                table: "RingDeviceGeneralSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AnimalDetectionEligible",
                table: "RingDeviceClientDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LivePipMode",
                table: "RingDeviceClientDeviceSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MaxResolutionModeEligible",
                table: "RingDeviceClientDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MotionStopEdgeEligible",
                table: "RingDeviceClientDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PersonIdentityEligible",
                table: "RingDeviceClientDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Recording24x7Eligible",
                table: "RingDeviceClientDeviceSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlickElimRecommendedMode",
                table: "RingDeviceBackendSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PackageWarningEnabled",
                table: "RingDeviceBackendSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SmartMediaDescriptionsLongEnabled",
                table: "RingDeviceBackendSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UserSpecifiedRecording24x7Ttl",
                table: "RingDeviceBackendSettings",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrepareTimeoutMs",
                table: "RingDeviceVodSettings");

            migrationBuilder.DropColumn(
                name: "Setting",
                table: "RingDeviceStreamSettings");

            migrationBuilder.DropColumn(
                name: "EnableLimitedNetworkRichNotifications",
                table: "RingDeviceSnapshotSettings");

            migrationBuilder.DropColumn(
                name: "FrequencySecsPowered",
                table: "RingDeviceSnapshotSettings");

            migrationBuilder.DropColumn(
                name: "EnableIndoorMode",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "EnableIrLed",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "EnablePirValidation",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "EnableRlmd",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "IrLedSettings",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "MotionSnoozePrivacyTimeout",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "PirMaskAdaptEnabled",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "RlmdDistance",
                table: "RingDeviceMotionSettings");

            migrationBuilder.DropColumn(
                name: "ActiveStreamingEventLedEnabled",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "AutoPowerEnabled",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "IfpMonitorEnabled",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "LogSelectedSink",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "LumaLightThreshold",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "LumaNightThreshold",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "NightMode",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "PowerMode",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "RebootPeriodDays",
                table: "RingDeviceGeneralSettings");

            migrationBuilder.DropColumn(
                name: "AnimalDetectionEligible",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "LivePipMode",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "MaxResolutionModeEligible",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "MotionStopEdgeEligible",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "PersonIdentityEligible",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "Recording24x7Eligible",
                table: "RingDeviceClientDeviceSettings");

            migrationBuilder.DropColumn(
                name: "FlickElimRecommendedMode",
                table: "RingDeviceBackendSettings");

            migrationBuilder.DropColumn(
                name: "PackageWarningEnabled",
                table: "RingDeviceBackendSettings");

            migrationBuilder.DropColumn(
                name: "SmartMediaDescriptionsLongEnabled",
                table: "RingDeviceBackendSettings");

            migrationBuilder.DropColumn(
                name: "UserSpecifiedRecording24x7Ttl",
                table: "RingDeviceBackendSettings");
        }
    }
}
