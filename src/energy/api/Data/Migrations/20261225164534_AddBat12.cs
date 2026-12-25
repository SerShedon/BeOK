using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBat12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bat12_ru_work_v1",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Answers = table.Column<int[]>(type: "integer[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bat12_ru_work_v1", x => x.Id);
                    table.CheckConstraint("ck_bat12_answers", "cardinality(\"Answers\") = 12 AND array_position(\"Answers\", NULL) IS NULL AND 1 <= ALL(\"Answers\") AND 5 >= ALL(\"Answers\")");
                    table.ForeignKey(
                        name: "FK_bat12_ru_work_v1_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bat12_ru_work_v1_OwnerId_CreatedAt",
                table: "bat12_ru_work_v1",
                columns: new[] { "OwnerId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bat12_ru_work_v1");
        }
    }
}
