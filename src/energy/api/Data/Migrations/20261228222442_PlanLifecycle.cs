using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlanLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CloseReason",
                table: "recovery_plans",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                table: "recovery_plans",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Log",
                table: "recovery_plans",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "recovery_plans",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LoadAtCheckIn",
                table: "recovery_checkins",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CloseReason",
                table: "recovery_plans");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "recovery_plans");

            migrationBuilder.DropColumn(
                name: "Log",
                table: "recovery_plans");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "recovery_plans");

            migrationBuilder.DropColumn(
                name: "LoadAtCheckIn",
                table: "recovery_checkins");
        }
    }
}
