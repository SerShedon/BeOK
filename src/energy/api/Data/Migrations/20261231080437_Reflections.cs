using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Reflections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reflections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Moment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Wish = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Step = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Interest = table.Column<int>(type: "integer", nullable: true),
                    Meaning = table.Column<int>(type: "integer", nullable: true),
                    Energy = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reflections", x => x.Id);
                    table.CheckConstraint("ck_reflection_scores", " \"Interest\" BETWEEN 1 AND 5 AND \"Meaning\" BETWEEN 1 AND 5 AND \"Energy\" BETWEEN 1 AND 5 ");
                    table.ForeignKey(
                        name: "FK_reflections_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reflections_OwnerId_CreatedAt",
                table: "reflections",
                columns: new[] { "OwnerId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reflections");
        }
    }
}
