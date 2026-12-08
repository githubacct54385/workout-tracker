using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExerciseSwaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExerciseSwaps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PlannedExerciseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseSwaps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExerciseSwaps_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExerciseSwaps_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExerciseSwaps_PlannedExercises_PlannedExerciseId",
                        column: x => x.PlannedExerciseId,
                        principalTable: "PlannedExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseSwaps_ExerciseId",
                table: "ExerciseSwaps",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseSwaps_PlannedExerciseId",
                table: "ExerciseSwaps",
                column: "PlannedExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseSwaps_UserId_Date_PlannedExerciseId",
                table: "ExerciseSwaps",
                columns: new[] { "UserId", "Date", "PlannedExerciseId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExerciseSwaps");
        }
    }
}
