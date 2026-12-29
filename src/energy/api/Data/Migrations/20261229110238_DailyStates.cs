using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeOk.Energy.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DailyStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "daily_states",
                columns: table => new
                {
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Zone = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Mood = table.Column<int>(type: "integer", nullable: true),
                    Energy = table.Column<int>(type: "integer", nullable: true),
                    Sleep = table.Column<int>(type: "integer", nullable: true),
                    SleepPlus = table.Column<bool>(type: "boolean", nullable: false),
                    Screen = table.Column<int>(type: "integer", nullable: true),
                    ScreenPlus = table.Column<bool>(type: "boolean", nullable: false),
                    Steps = table.Column<int>(type: "integer", nullable: true),
                    StepsPlus = table.Column<bool>(type: "boolean", nullable: false),
                    Goal = table.Column<int>(type: "integer", nullable: false),
                    Rest = table.Column<bool>(type: "boolean", nullable: true),
                    Alcohol = table.Column<bool>(type: "boolean", nullable: true),
                    Walk = table.Column<bool>(type: "boolean", nullable: true),
                    WalkAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Stretch = table.Column<bool>(type: "boolean", nullable: true),
                    Workout = table.Column<bool>(type: "boolean", nullable: false),
                    Music = table.Column<bool>(type: "boolean", nullable: false),
                    Talk = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_daily_states", x => new { x.OwnerId, x.Day });
                    table.CheckConstraint("ck_daily_minutes", " \"Screen\" BETWEEN 0 AND 1440 AND \"Sleep\" BETWEEN 0 AND 1440 ");
                    table.CheckConstraint("ck_daily_ratings", " \"Mood\" BETWEEN 1 AND 5 AND \"Energy\" BETWEEN 1 AND 5 ");
                    table.CheckConstraint("ck_daily_steps", " \"Steps\" BETWEEN 0 AND 200000 AND \"Goal\" BETWEEN 1 AND 200000 ");
                    table.ForeignKey(
                        name: "FK_daily_states_users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "daily_states");
        }
    }
}
