using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthScalarTypedFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AcPower",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BatterySave",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Channel",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrentBandwidthCategory",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EgressTxRate",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EgressTxRateCategory",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EncryptionGroupError",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FastPingHop1Score",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IperfTcpThroughput",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NightLightState",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrefRunMode",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RunMode",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TxRate",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AcPower",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "BatterySave",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "CurrentBandwidthCategory",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "EgressTxRate",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "EgressTxRateCategory",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "EncryptionGroupError",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "FastPingHop1Score",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "IperfTcpThroughput",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "NightLightState",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "PrefRunMode",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "RunMode",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "TxRate",
                table: "RingDeviceHealthExtras");
        }
    }
}
