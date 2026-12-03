using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WorkoutTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBodyweightPushPullExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000012"),
                column: "Description",
                value: "Hips high in an upside-down V; bend your elbows to lower your head toward the floor and press back up.");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000030"),
                column: "Description",
                value: "Lie face down on the machine and curl your heels toward your glutes.");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000034"),
                column: "Description",
                value: "Lie on your side and lift your bottom leg toward the ceiling.");

            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "Description", "Equipment", "Kind", "MuscleGroup", "Name", "Status" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000043"), "Feet up on a bench or chair, hands on the floor; lower your chest to the floor and push back up.", "None", "Strength", "Chest", "Decline push-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000044"), "Hands close together under your chest, thumbs and index fingers touching; lower your chest to your hands and push back up.", "None", "Strength", "Triceps", "Diamond push-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000045"), "From a high plank, push your hips up and back into an upside-down V, then return to the plank.", "None", "Strength", "Shoulders", "Plank to downward dog", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000046"), "Lie under a sturdy table or a low bar, grip the edge and pull your chest up to it with your body straight.", "None", "Strength", "UpperBack", "Inverted row", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000047"), "Start with your chin over the bar (jump or step up), then lower yourself as slowly as you can.", "None", "Strength", "Lats", "Negative pull-up", "Approved" }
                });

            migrationBuilder.InsertData(
                table: "ExerciseHelperMuscles",
                columns: new[] { "ExerciseId", "MuscleGroup" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000043"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000043"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000043"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000044"), "Chest" },
                    { new Guid("5eed0000-0000-4000-8000-000000000044"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000044"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000045"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000045"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000045"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000046"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000046"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000046"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000046"), "Lats" },
                    { new Guid("5eed0000-0000-4000-8000-000000000047"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000047"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000047"), "UpperBack" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000043"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000043"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000043"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000044"), "Chest" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000044"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000044"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000045"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000045"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000045"), "UpperBack" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000046"), "Biceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000046"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000046"), "Forearms" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000046"), "Lats" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000047"), "Biceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000047"), "Forearms" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000047"), "UpperBack" });

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000043"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000044"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000045"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000046"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000047"));

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000012"),
                column: "Description",
                value: "Hips high in an upside-down V; bend your elbows to lower your head towards the floor and press back up.");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000030"),
                column: "Description",
                value: "Lie face down on the machine and curl your heels towards your glutes.");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000034"),
                column: "Description",
                value: "Lie on your side and lift your bottom leg towards the ceiling.");
        }
    }
}
