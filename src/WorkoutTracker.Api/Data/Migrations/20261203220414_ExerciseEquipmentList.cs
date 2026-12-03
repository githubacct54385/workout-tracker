using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WorkoutTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExerciseEquipmentList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // #41: an exercise's equipment becomes a list in its own table.
            migrationBuilder.CreateTable(
                name: "ExerciseEquipment",
                columns: table => new
                {
                    ExerciseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Equipment = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseEquipment", x => new { x.ExerciseId, x.Equipment });
                    table.ForeignKey(
                        name: "FK_ExerciseEquipment_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Copy every exercise's single item into the new table first, so no
            // exercise (seeded or not) loses its equipment. "None" (bodyweight)
            // becomes no rows.
            migrationBuilder.Sql(
                """
                INSERT INTO "ExerciseEquipment" ("ExerciseId", "Equipment")
                SELECT "Id", "Equipment" FROM "Exercises"
                WHERE "Equipment" IS NOT NULL AND "Equipment" <> 'None';
                """);

            // Plain SQL rather than DropColumn: EF Core's SQLite provider moves a
            // DropColumn table rebuild to the end of the migration, after the
            // inserts below, which would fail on the old NOT NULL column.
            migrationBuilder.Sql("""ALTER TABLE "Exercises" DROP COLUMN "Equipment";""");

            // The items seeded exercises gain on top of the one copied above.
            migrationBuilder.InsertData(
                table: "ExerciseEquipment",
                columns: new[] { "Equipment", "ExerciseId" },
                values: new object[,]
                {
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000002") },
                    { "PullUpBar", new Guid("5eed0000-0000-4000-8000-000000000007") },
                    { "PullUpBar", new Guid("5eed0000-0000-4000-8000-000000000015") },
                    { "PullUpBar", new Guid("5eed0000-0000-4000-8000-000000000020") },
                    { "SquatRack", new Guid("5eed0000-0000-4000-8000-000000000026") },
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000032") },
                    { "PullUpBar", new Guid("5eed0000-0000-4000-8000-000000000047") }
                });

            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "Description", "Kind", "MuscleGroup", "Name", "Status" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000048"), "Hold one dumbbell upright against your chest and squat until your thighs are level with the floor, then stand up.", "Strength", "Quads", "Goblet squat", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000049"), "Hold the dumbbells at your sides, step forward and lower your back knee toward the floor, then push back up.", "Strength", "Quads", "Dumbbell lunge", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000050"), "Lie on a bench, lower the dumbbells to the sides of your chest and press them back up.", "Strength", "Chest", "Dumbbell bench press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000051"), "On a bench set to an incline, lower the dumbbells to your upper chest and press them back up.", "Strength", "Chest", "Incline dumbbell press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000052"), "Lie on the floor, lower the dumbbells until your upper arms touch the floor and press them back up.", "Strength", "Chest", "Dumbbell floor press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000053"), "Lie across a bench holding one dumbbell over your chest with both hands; lower it behind your head with slightly bent arms and pull it back.", "Strength", "Lats", "Dumbbell pullover", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000054"), "Upper back on a bench, a dumbbell on your hips; drive your hips up and squeeze.", "Strength", "Glutes", "Dumbbell hip thrust", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000055"), "Lie face down with your arms overhead, just off the floor; pull your elbows down to your sides, squeezing your back, then reach overhead again.", "Strength", "Lats", "Prone lat pulldown", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000056"), "Stand on the middle of a towel, hold both ends and curl them up, pressing down with your foot so you curl against it.", "Strength", "Biceps", "Towel biceps curl", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000057"), "Hold a rolled-up towel in both hands and wring it as hard as you can one way, then the other.", "Strength", "Forearms", "Towel wring", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000058"), "Lie face down with your arms at your sides, just off the floor; sweep them out and overhead in a wide arc and back, keeping them lifted.", "Strength", "UpperBack", "Reverse snow angel", "Approved" }
                });

            migrationBuilder.InsertData(
                table: "ExerciseEquipment",
                columns: new[] { "Equipment", "ExerciseId" },
                values: new object[,]
                {
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000048") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000049") },
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000050") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000050") },
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000051") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000051") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000052") },
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000053") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000053") },
                    { "Bench", new Guid("5eed0000-0000-4000-8000-000000000054") },
                    { "Dumbbell", new Guid("5eed0000-0000-4000-8000-000000000054") }
                });

            migrationBuilder.InsertData(
                table: "ExerciseHelperMuscles",
                columns: new[] { "ExerciseId", "MuscleGroup" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000048"), "Adductors" },
                    { new Guid("5eed0000-0000-4000-8000-000000000048"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000048"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000049"), "Adductors" },
                    { new Guid("5eed0000-0000-4000-8000-000000000049"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000049"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000050"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000050"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000051"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000051"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000052"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000052"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000053"), "Chest" },
                    { new Guid("5eed0000-0000-4000-8000-000000000053"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000053"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000054"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000054"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000055"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000055"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000055"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000056"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000057"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000058"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000058"), "Shoulders" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Equipment",
                table: "Exercises",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            // Back to one item: the first one that is not a bench, rack or
            // pull-up bar, which the old single column had no values for.
            migrationBuilder.Sql(
                """
                UPDATE "Exercises" SET "Equipment" = COALESCE(
                    (SELECT "Equipment" FROM "ExerciseEquipment"
                     WHERE "ExerciseEquipment"."ExerciseId" = "Exercises"."Id"
                       AND "Equipment" NOT IN ('Bench', 'SquatRack', 'PullUpBar')
                     ORDER BY "Equipment" LIMIT 1),
                    'None');
                """);

            migrationBuilder.DropTable(
                name: "ExerciseEquipment");

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000048"), "Adductors" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000048"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000048"), "Glutes" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000049"), "Adductors" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000049"), "Glutes" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000049"), "Hamstrings" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000050"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000050"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000051"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000051"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000052"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000052"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000053"), "Chest" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000053"), "Core" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000053"), "Triceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000054"), "Hamstrings" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000054"), "Quads" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000055"), "Biceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000055"), "LowerBack" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000055"), "UpperBack" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000056"), "Forearms" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000057"), "Biceps" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000058"), "LowerBack" });

            migrationBuilder.DeleteData(
                table: "ExerciseHelperMuscles",
                keyColumns: new[] { "ExerciseId", "MuscleGroup" },
                keyValues: new object[] { new Guid("5eed0000-0000-4000-8000-000000000058"), "Shoulders" });

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000048"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000049"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000050"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000051"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000052"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000053"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000054"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000055"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000056"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000057"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000058"));
        }
    }
}
