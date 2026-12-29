using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyRatingTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EnergyAt",
                table: "daily_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MoodAt",
                table: "daily_states",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnergyAt",
                table: "daily_states");

            migrationBuilder.DropColumn(
                name: "MoodAt",
                table: "daily_states");
        }
    }
}
