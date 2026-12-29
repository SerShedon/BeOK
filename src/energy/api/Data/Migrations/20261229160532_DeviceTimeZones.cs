using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DeviceTimeZones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "recovery_checkins",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "energy_events",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "recovery_checkins");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "energy_events");
        }
    }
}
