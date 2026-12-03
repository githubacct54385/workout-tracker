using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WorkoutTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedExerciseLibrary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExerciseHelperMuscles",
                columns: table => new
                {
                    ExerciseId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MuscleGroup = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseHelperMuscles", x => new { x.ExerciseId, x.MuscleGroup });
                    table.ForeignKey(
                        name: "FK_ExerciseHelperMuscles_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Exercises",
                columns: new[] { "Id", "Description", "Equipment", "Kind", "MuscleGroup", "Name", "Status" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000001"), "Hands under shoulders, body in a straight line; lower your chest to the floor and push back up.", "None", "Strength", "Chest", "Push-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000002"), "Lie on a bench, lower the bar to mid-chest and press it back up.", "Barbell", "Strength", "Chest", "Barbell bench press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000003"), "Stand between the cables and bring your hands together in front of your chest with a slight bend in the elbows.", "Cable", "Strength", "Chest", "Cable chest fly", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000004"), "Lie face down and lift your arms into a Y, then a T, then a W, squeezing your shoulder blades.", "None", "Strength", "UpperBack", "Prone Y-T-W raise", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000005"), "Hinge at the hips with a flat back and pull the dumbbells to your ribs.", "Dumbbell", "Strength", "UpperBack", "Dumbbell bent-over row", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000006"), "Hold a band at shoulder height with straight arms and pull it apart until it touches your chest.", "ResistanceBand", "Strength", "UpperBack", "Band pull-apart", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000007"), "Hang from a bar with palms facing away and pull until your chin is over the bar.", "None", "Strength", "Lats", "Pull-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000008"), "Pull the bar down to your upper chest, leading with your elbows.", "Machine", "Strength", "Lats", "Lat pulldown", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000009"), "Lie face down and lift your arms, chest and legs off the floor; hold.", "None", "Strength", "LowerBack", "Superman hold", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000010"), "On a back-extension bench, lower your upper body and raise it until it is in line with your legs.", "Machine", "Strength", "LowerBack", "Back extension", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "With a flat back, push the floor away and stand up with the bar close to your legs.", "Barbell", "Strength", "LowerBack", "Barbell deadlift", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000012"), "Hips high in an upside-down V; bend your elbows to lower your head towards the floor and press back up.", "None", "Strength", "Shoulders", "Pike push-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000013"), "Press the dumbbells from shoulder height to overhead.", "Dumbbell", "Strength", "Shoulders", "Dumbbell shoulder press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000014"), "Raise the dumbbells out to the sides until your arms are level with your shoulders.", "Dumbbell", "Strength", "Shoulders", "Dumbbell lateral raise", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000015"), "Hang from a bar with palms facing you and pull until your chin is over the bar.", "None", "Strength", "Biceps", "Chin-up", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000016"), "Keep your elbows at your sides and curl the dumbbells up to your shoulders.", "Dumbbell", "Strength", "Biceps", "Dumbbell biceps curl", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000017"), "Stand on the band and curl the handles up to your shoulders.", "ResistanceBand", "Strength", "Biceps", "Band biceps curl", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000018"), "Hands on a bench or chair behind you; bend your elbows to lower your hips and press back up.", "None", "Strength", "Triceps", "Bench dip", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000019"), "Hold one dumbbell overhead with both hands, lower it behind your head and straighten your arms.", "Dumbbell", "Strength", "Triceps", "Overhead dumbbell triceps extension", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000020"), "Hang from a bar with straight arms for as long as you can hold on.", "None", "Strength", "Forearms", "Dead hang", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000021"), "Hold a heavy kettlebell in each hand and walk tall.", "Kettlebell", "Strength", "Forearms", "Farmer's carry", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000022"), "Rest your forearms on your thighs, palms up, and curl the dumbbells with your wrists.", "Dumbbell", "Strength", "Forearms", "Dumbbell wrist curl", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000023"), "Hold a straight line from head to heels on your forearms and toes.", "None", "Strength", "Core", "Plank", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000024"), "Stand side-on to the cable and press the handle straight out without letting it twist you.", "Cable", "Strength", "Core", "Cable Pallof press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000025"), "Sit your hips back and down until your thighs are level with the floor, then stand up.", "None", "Strength", "Quads", "Bodyweight squat", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "With the bar on your upper back, squat until your thighs are level with the floor and stand up.", "Barbell", "Strength", "Quads", "Barbell back squat", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000027"), "Lower the platform until your knees are bent to about 90 degrees and press it back up.", "Machine", "Strength", "Quads", "Leg press", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000028"), "Stand on one leg and hinge forward with a flat back until you feel the stretch, then stand up.", "None", "Strength", "Hamstrings", "Bodyweight single-leg Romanian deadlift", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000029"), "With soft knees and a flat back, slide the dumbbells down your legs and stand back up.", "Dumbbell", "Strength", "Hamstrings", "Dumbbell Romanian deadlift", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000030"), "Lie face down on the machine and curl your heels towards your glutes.", "Machine", "Strength", "Hamstrings", "Lying leg curl", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000031"), "Lie on your back, feet flat, and drive your hips up until your body is straight from knees to shoulders.", "None", "Strength", "Glutes", "Glute bridge", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000032"), "Upper back on a bench, bar across your hips; drive your hips up and squeeze.", "Barbell", "Strength", "Glutes", "Barbell hip thrust", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000033"), "Hinge at the hips and snap them forward to swing the kettlebell to chest height.", "Kettlebell", "Strength", "Glutes", "Kettlebell swing", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000034"), "Lie on your side and lift your bottom leg towards the ceiling.", "None", "Strength", "Adductors", "Side-lying hip adduction", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000035"), "Feet wide, toes out, hold a dumbbell between your legs and squat down and up.", "Dumbbell", "Strength", "Adductors", "Dumbbell sumo squat", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000036"), "Stand on one foot on a step and rise onto your toes, then lower your heel below the step.", "None", "Strength", "Calves", "Single-leg calf raise", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000037"), "Hold the dumbbells at your sides and rise onto your toes.", "Dumbbell", "Strength", "Calves", "Dumbbell calf raise", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Squat, jump your feet back to a push-up, jump them in again and jump up.", "None", "Strength", "FullBody", "Burpee", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Squat with dumbbells at your shoulders and press them overhead as you stand up.", "Dumbbell", "Strength", "FullBody", "Dumbbell thruster", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000040"), "Run at a pace you can keep for the whole session.", "None", "Cardio", "Quads", "Running", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000041"), "Ride a bike or a stationary bike at a steady pace.", "Machine", "Cardio", "Quads", "Cycling", "Approved" },
                    { new Guid("5eed0000-0000-4000-8000-000000000042"), "Walk briskly at a pace that raises your breathing.", "None", "Cardio", "Quads", "Walking", "Approved" }
                });

            migrationBuilder.InsertData(
                table: "ExerciseHelperMuscles",
                columns: new[] { "ExerciseId", "MuscleGroup" },
                values: new object[,]
                {
                    { new Guid("5eed0000-0000-4000-8000-000000000001"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000001"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000001"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000002"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000002"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000003"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000004"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000004"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000005"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000005"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000005"), "Lats" },
                    { new Guid("5eed0000-0000-4000-8000-000000000005"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000006"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000007"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000007"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000007"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000008"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000008"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000009"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000009"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000010"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000010"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000011"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000012"), "Chest" },
                    { new Guid("5eed0000-0000-4000-8000-000000000012"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000013"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000013"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000014"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000015"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000015"), "Lats" },
                    { new Guid("5eed0000-0000-4000-8000-000000000015"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000016"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000017"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000018"), "Chest" },
                    { new Guid("5eed0000-0000-4000-8000-000000000018"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000019"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000019"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000020"), "Lats" },
                    { new Guid("5eed0000-0000-4000-8000-000000000020"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000021"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000021"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000021"), "UpperBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000022"), "Biceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000023"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000023"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000024"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000024"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000025"), "Adductors" },
                    { new Guid("5eed0000-0000-4000-8000-000000000025"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000025"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "Adductors" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000026"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000027"), "Adductors" },
                    { new Guid("5eed0000-0000-4000-8000-000000000027"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000027"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000028"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000028"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000028"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000029"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000029"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000029"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000030"), "Calves" },
                    { new Guid("5eed0000-0000-4000-8000-000000000031"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000031"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000032"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000032"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000033"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000033"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000033"), "LowerBack" },
                    { new Guid("5eed0000-0000-4000-8000-000000000033"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000034"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000035"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000035"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000036"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000037"), "Forearms" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Chest" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000038"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Core" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Quads" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Shoulders" },
                    { new Guid("5eed0000-0000-4000-8000-000000000039"), "Triceps" },
                    { new Guid("5eed0000-0000-4000-8000-000000000040"), "Calves" },
                    { new Guid("5eed0000-0000-4000-8000-000000000040"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000040"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000041"), "Calves" },
                    { new Guid("5eed0000-0000-4000-8000-000000000041"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000041"), "Hamstrings" },
                    { new Guid("5eed0000-0000-4000-8000-000000000042"), "Calves" },
                    { new Guid("5eed0000-0000-4000-8000-000000000042"), "Glutes" },
                    { new Guid("5eed0000-0000-4000-8000-000000000042"), "Hamstrings" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExerciseHelperMuscles");

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000007"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000008"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000009"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000010"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000011"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000012"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000013"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000014"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000015"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000016"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000017"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000018"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000019"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000020"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000021"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000022"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000023"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000024"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000025"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000026"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000027"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000028"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000029"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000030"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000031"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000032"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000033"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000034"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000035"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000036"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000037"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000038"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000039"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000040"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000041"));

            migrationBuilder.DeleteData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: new Guid("5eed0000-0000-4000-8000-000000000042"));
        }
    }
}
