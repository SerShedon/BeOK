using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecoveryPlanAndCheckIns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "recovery_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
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
                });

            migrationBuilder.CreateTable(
                name: "recovery_checkins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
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
                });

            migrationBuilder.CreateIndex(
                name: "IX_recovery_checkins_CreatedAt",
                table: "recovery_checkins",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_checkins_RecoveryPlanId",
                table: "recovery_checkins",
                column: "RecoveryPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_plans_IsActive",
                table: "recovery_plans",
                column: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "recovery_checkins");

            migrationBuilder.DropTable(
                name: "recovery_plans");
        }
    }
}
