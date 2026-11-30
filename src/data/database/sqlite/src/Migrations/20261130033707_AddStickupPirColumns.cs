using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddStickupPirColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MotionZonesPirSensitivity1",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MotionZonesPirSensitivity2",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MotionZonesPirSensitivity3",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MotionZonesPirZoneMask",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PirSensitivity1",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PirSensitivity2",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PirSensitivity3",
                table: "RingDeviceStickupSettings",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MotionZonesPirSensitivity1",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "MotionZonesPirSensitivity2",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "MotionZonesPirSensitivity3",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "MotionZonesPirZoneMask",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "PirSensitivity1",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "PirSensitivity2",
                table: "RingDeviceStickupSettings");

            migrationBuilder.DropColumn(
                name: "PirSensitivity3",
                table: "RingDeviceStickupSettings");
        }
    }
}
