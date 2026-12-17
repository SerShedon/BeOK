using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialEnergyEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "energy_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<short>(type: "smallint", nullable: false),
                    Type = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Context = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Impact = table.Column<int>(type: "integer", nullable: false),
                    Effort = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_energy_events", x => x.Id);
                    table.CheckConstraint("ck_energy_events_kind", "\"Kind\" IN (1, 2)");
                    table.CheckConstraint("ck_energy_events_impact", "\"Impact\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_energy_events_effort", "\"Effort\" IS NULL OR \"Effort\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_energy_events_effort_by_kind", "(\"Kind\" = 1 AND \"Effort\" IS NULL) OR (\"Kind\" = 2 AND \"Effort\" IS NOT NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_energy_events_CreatedAt",
                table: "energy_events",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "energy_events");
        }
    }
}
