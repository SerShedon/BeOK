using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueActivePlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_recovery_plans_IsActive",
                table: "recovery_plans");

            // Keep the newest active plan per owner, preserving all history.
            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id", row_number() OVER (
                        PARTITION BY "OwnerId" ORDER BY "CreatedAt" DESC, "Id" DESC
                    ) AS position
                    FROM recovery_plans WHERE "IsActive"
                )
                UPDATE recovery_plans SET "IsActive" = FALSE
                WHERE "Id" IN (SELECT "Id" FROM ranked WHERE position > 1);
                """);

            migrationBuilder.CreateIndex(
                name: "UX_recovery_active_owner",
                table: "recovery_plans",
                column: "OwnerId",
                unique: true,
                filter: "\"IsActive\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_recovery_active_owner",
                table: "recovery_plans");

            migrationBuilder.CreateIndex(
                name: "IX_recovery_plans_IsActive",
                table: "recovery_plans",
                column: "IsActive");
        }
    }
}
