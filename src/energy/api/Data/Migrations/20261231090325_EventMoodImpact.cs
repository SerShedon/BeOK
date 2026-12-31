using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class EventMoodImpact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MoodImpact",
                table: "energy_events",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_energy_events_mood",
                table: "energy_events",
                sql: "\"MoodImpact\" BETWEEN -2 AND 2");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_energy_events_mood",
                table: "energy_events");

            migrationBuilder.DropColumn(
                name: "MoodImpact",
                table: "energy_events");
        }
    }
}
