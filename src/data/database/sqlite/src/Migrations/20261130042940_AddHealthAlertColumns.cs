using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class AddHealthAlertColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AlertBattery",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AlertOtaStatus",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AlertPrivacyCoverEnabled",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AlertSidewalkConnection",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlertBattery",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "AlertOtaStatus",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "AlertPrivacyCoverEnabled",
                table: "RingDeviceHealthExtras");

            migrationBuilder.DropColumn(
                name: "AlertSidewalkConnection",
                table: "RingDeviceHealthExtras");
        }
    }
}
