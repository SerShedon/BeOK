using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Factors = table.Column<int[]>(type: "integer[]", nullable: false),
                    Zones = table.Column<int[]>(type: "integer[]", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessments", x => x.Id);
                    table.CheckConstraint("ck_assessment_factors", "cardinality(\"Factors\") = 5 AND 0 <= ALL(\"Factors\") AND 3 >= ALL(\"Factors\")");
                    table.CheckConstraint("ck_assessment_zones", "cardinality(\"Zones\") = 4 AND 0 <= ALL(\"Zones\") AND 3 >= ALL(\"Zones\")");
                    table.ForeignKey(
                        name: "FK_assessments_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessments_OwnerId_CreatedAt",
                table: "assessments",
                columns: new[] { "OwnerId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessments");
        }
    }
}
