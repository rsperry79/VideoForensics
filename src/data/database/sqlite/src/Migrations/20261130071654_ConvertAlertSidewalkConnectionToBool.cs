using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoForensics.Data.Database.Sqlite.Migrations
{
    /// <inheritdoc />
    public partial class ConvertAlertSidewalkConnectionToBool : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Ring sends alerts.sidewalk_connection as a JSON boolean; earlier rows were stored as the text "true"/"false".
            migrationBuilder.Sql(
                "UPDATE RingDeviceHealthExtras SET AlertSidewalkConnection = CASE AlertSidewalkConnection WHEN 'true' THEN '1' WHEN 'false' THEN '0' ELSE NULL END WHERE AlertSidewalkConnection IS NOT NULL;");

            migrationBuilder.AlterColumn<bool>(
                name: "AlertSidewalkConnection",
                table: "RingDeviceHealthExtras",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "AlertSidewalkConnection",
                table: "RingDeviceHealthExtras",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
