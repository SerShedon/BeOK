using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ActivityTools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RestDays",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "PlanId",
                table: "personal_quests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviousId",
                table: "personal_quests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rating",
                table: "personal_quests",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StepKey",
                table: "personal_quests",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "event_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Context = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Impact = table.Column<int>(type: "integer", nullable: false),
                    Effort = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_templates", x => x.Id);
                    table.CheckConstraint("ck_template_values", " \"Impact\" BETWEEN 1 AND 5 AND (\"Effort\" IS NULL OR \"Effort\" BETWEEN 1 AND 5) ");
                    table.ForeignKey(
                        name: "FK_event_templates_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_rest",
                table: "users",
                sql: " \"RestDays\" BETWEEN 0 AND 127 ");

            migrationBuilder.CreateIndex(
                name: "IX_event_templates_OwnerId",
                table: "event_templates",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_templates");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_rest",
                table: "users");

            migrationBuilder.DropColumn(
                name: "RestDays",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PlanId",
                table: "personal_quests");

            migrationBuilder.DropColumn(
                name: "PreviousId",
                table: "personal_quests");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "personal_quests");

            migrationBuilder.DropColumn(
                name: "StepKey",
                table: "personal_quests");
        }
    }
}
