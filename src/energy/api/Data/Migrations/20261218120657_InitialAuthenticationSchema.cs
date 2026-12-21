using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialAuthenticationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExternalId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Username = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "energy_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.CheckConstraint("ck_energy_events_effort", "\"Effort\" IS NULL OR \"Effort\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_energy_events_effort_by_kind", "(\"Kind\" = 1 AND \"Effort\" IS NULL) OR (\"Kind\" = 2 AND \"Effort\" IS NOT NULL)");
                    table.CheckConstraint("ck_energy_events_impact", "\"Impact\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_energy_events_kind", "\"Kind\" IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_energy_events_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recovery_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    GoalText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    HorizonDays = table.Column<int>(type: "integer", nullable: false),
                    CriteriaText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    LoadScore = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Priorities = table.Column<List<string>>(type: "text[]", nullable: false),
                    Practices = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recovery_plans", x => x.Id);
                    table.CheckConstraint("ck_recovery_plans_horizon", "\"HorizonDays\" BETWEEN 3 AND 21");
                    table.CheckConstraint("ck_recovery_plans_load", "\"LoadScore\" >= 0");
                    table.ForeignKey(
                        name: "FK_recovery_plans_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recovery_checkins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecoveryPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Energy = table.Column<int>(type: "integer", nullable: false),
                    Stress = table.Column<int>(type: "integer", nullable: false),
                    Progress = table.Column<short>(type: "smallint", nullable: false),
                    Overload = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recovery_checkins", x => x.Id);
                    table.CheckConstraint("ck_recovery_checkins_energy", "\"Energy\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_recovery_checkins_progress", "\"Progress\" IN (1, 2, 3)");
                    table.CheckConstraint("ck_recovery_checkins_stress", "\"Stress\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_recovery_checkins_recovery_plans_RecoveryPlanId",
                        column: x => x.RecoveryPlanId,
                        principalTable: "recovery_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_recovery_checkins_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_energy_events_CreatedAt",
                table: "energy_events",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_energy_events_OwnerId",
                table: "energy_events",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_checkins_CreatedAt",
                table: "recovery_checkins",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_checkins_OwnerId",
                table: "recovery_checkins",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_checkins_RecoveryPlanId",
                table: "recovery_checkins",
                column: "RecoveryPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_plans_IsActive",
                table: "recovery_plans",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_plans_OwnerId",
                table: "recovery_plans",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_users_ExternalId",
                table: "users",
                column: "ExternalId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "energy_events");

            migrationBuilder.DropTable(
                name: "recovery_checkins");

            migrationBuilder.DropTable(
                name: "recovery_plans");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
