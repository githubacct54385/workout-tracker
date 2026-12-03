using WorkoutTracker.Shared.Models;
using static WorkoutTracker.Shared.Models.Equipment;
using static WorkoutTracker.Shared.Models.MuscleGroup;

namespace WorkoutTracker.Api.Data.Seed;

/// <summary>
/// The starter exercise library, written to the database by migrations.
/// Each row lists the equipment the exercise needs: [] is bodyweight, and
/// [Barbell, Bench] needs both.
/// Each exercise keeps its fixed ID forever, so plans and later migrations can
/// refer to it: never change or reuse an ID. To change the list, edit it here
/// and add a new migration.
/// </summary>
public static class ExerciseSeed
{
    private static readonly SeedRow[] Rows =
    [
        // Chest
        Strength(1, "Push-up", "Hands under shoulders, body in a straight line; lower your chest to the floor and push back up.", Chest, [], Triceps, Shoulders, Core),
        Strength(2, "Barbell bench press", "Lie on a bench, lower the bar to mid-chest and press it back up.", Chest, [Barbell, Bench], Triceps, Shoulders),
        Strength(3, "Cable chest fly", "Stand between the cables and bring your hands together in front of your chest with a slight bend in the elbows.", Chest, [Cable], Shoulders),

        // Upper back
        Strength(4, "Prone Y-T-W raise", "Lie face down and lift your arms into a Y, then a T, then a W, squeezing your shoulder blades.", UpperBack, [], Shoulders, LowerBack),
        Strength(5, "Dumbbell bent-over row", "Hinge at the hips with a flat back and pull the dumbbells to your ribs.", UpperBack, [Dumbbell], Lats, Biceps, Forearms, LowerBack),
        Strength(6, "Band pull-apart", "Hold a band at shoulder height with straight arms and pull it apart until it touches your chest.", UpperBack, [ResistanceBand], Shoulders),

        // Lats
        Strength(7, "Pull-up", "Hang from a bar with palms facing away and pull until your chin is over the bar.", Lats, [PullUpBar], Biceps, UpperBack, Forearms),
        Strength(8, "Lat pulldown", "Pull the bar down to your upper chest, leading with your elbows.", Lats, [Machine], Biceps, UpperBack),

        // Lower back
        Strength(9, "Superman hold", "Lie face down and lift your arms, chest and legs off the floor; hold.", LowerBack, [], Glutes, Hamstrings),
        Strength(10, "Back extension", "On a back-extension bench, lower your upper body and raise it until it is in line with your legs.", LowerBack, [Machine], Glutes, Hamstrings),
        Strength(11, "Barbell deadlift", "With a flat back, push the floor away and stand up with the bar close to your legs.", LowerBack, [Barbell], Glutes, Hamstrings, Quads, UpperBack, Forearms),

        // Shoulders
        Strength(12, "Pike push-up", "Hips high in an upside-down V; bend your elbows to lower your head toward the floor and press back up.", Shoulders, [], Triceps, Chest),
        Strength(13, "Dumbbell shoulder press", "Press the dumbbells from shoulder height to overhead.", Shoulders, [Dumbbell], Triceps, UpperBack),
        Strength(14, "Dumbbell lateral raise", "Raise the dumbbells out to the sides until your arms are level with your shoulders.", Shoulders, [Dumbbell], UpperBack),

        // Biceps
        Strength(15, "Chin-up", "Hang from a bar with palms facing you and pull until your chin is over the bar.", Biceps, [PullUpBar], Lats, UpperBack, Forearms),
        Strength(16, "Dumbbell biceps curl", "Keep your elbows at your sides and curl the dumbbells up to your shoulders.", Biceps, [Dumbbell], Forearms),
        Strength(17, "Band biceps curl", "Stand on the band and curl the handles up to your shoulders.", Biceps, [ResistanceBand], Forearms),

        // Triceps
        Strength(18, "Bench dip", "Hands on a bench or chair behind you; bend your elbows to lower your hips and press back up.", Triceps, [], Chest, Shoulders),
        Strength(19, "Overhead dumbbell triceps extension", "Hold one dumbbell overhead with both hands, lower it behind your head and straighten your arms.", Triceps, [Dumbbell], Shoulders, Core),

        // Forearms
        Strength(20, "Dead hang", "Hang from a bar with straight arms for as long as you can hold on.", Forearms, [PullUpBar], Lats, Shoulders),
        Strength(21, "Farmer's carry", "Hold a heavy kettlebell in each hand and walk tall.", Forearms, [Kettlebell], Core, UpperBack, Shoulders),
        Strength(22, "Dumbbell wrist curl", "Rest your forearms on your thighs, palms up, and curl the dumbbells with your wrists.", Forearms, [Dumbbell], Biceps),

        // Core
        Strength(23, "Plank", "Hold a straight line from head to heels on your forearms and toes.", Core, [], Shoulders, Glutes),
        Strength(24, "Cable Pallof press", "Stand side-on to the cable and press the handle straight out without letting it twist you.", Core, [Cable], Shoulders, Glutes),

        // Quads
        Strength(25, "Bodyweight squat", "Sit your hips back and down until your thighs are level with the floor, then stand up.", Quads, [], Glutes, Hamstrings, Adductors),
        Strength(26, "Barbell back squat", "With the bar on your upper back, squat until your thighs are level with the floor and stand up.", Quads, [Barbell, SquatRack], Glutes, Adductors, Hamstrings, LowerBack, Core),
        Strength(27, "Leg press", "Lower the platform until your knees are bent to about 90 degrees and press it back up.", Quads, [Machine], Glutes, Hamstrings, Adductors),

        // Hamstrings
        Strength(28, "Bodyweight single-leg Romanian deadlift", "Stand on one leg and hinge forward with a flat back until you feel the stretch, then stand up.", Hamstrings, [], Glutes, LowerBack, Core),
        Strength(29, "Dumbbell Romanian deadlift", "With soft knees and a flat back, slide the dumbbells down your legs and stand back up.", Hamstrings, [Dumbbell], Glutes, LowerBack, Forearms),
        Strength(30, "Lying leg curl", "Lie face down on the machine and curl your heels toward your glutes.", Hamstrings, [Machine], Calves),

        // Glutes
        Strength(31, "Glute bridge", "Lie on your back, feet flat, and drive your hips up until your body is straight from knees to shoulders.", Glutes, [], Hamstrings, Core),
        Strength(32, "Barbell hip thrust", "Upper back on a bench, bar across your hips; drive your hips up and squeeze.", Glutes, [Barbell, Bench], Hamstrings, Quads),
        Strength(33, "Kettlebell swing", "Hinge at the hips and snap them forward to swing the kettlebell to chest height.", Glutes, [Kettlebell], Hamstrings, LowerBack, Core, Shoulders),

        // Adductors
        Strength(34, "Side-lying hip adduction", "Lie on your side and lift your bottom leg toward the ceiling.", Adductors, [], Core),
        Strength(35, "Dumbbell sumo squat", "Feet wide, toes out, hold a dumbbell between your legs and squat down and up.", Adductors, [Dumbbell], Quads, Glutes),

        // Calves
        Strength(36, "Single-leg calf raise", "Stand on one foot on a step and rise onto your toes, then lower your heel below the step.", Calves, [], Core),
        Strength(37, "Dumbbell calf raise", "Hold the dumbbells at your sides and rise onto your toes.", Calves, [Dumbbell], Forearms),

        // Full body
        Strength(38, "Burpee", "Squat, jump your feet back to a push-up, jump them in again and jump up.", FullBody, [], Chest, Shoulders, Triceps, Core, Quads),
        Strength(39, "Dumbbell thruster", "Squat with dumbbells at your shoulders and press them overhead as you stand up.", FullBody, [Dumbbell], Quads, Glutes, Shoulders, Triceps, Core),

        // Cardio
        Cardio(40, "Running", "Run at a pace you can keep for the whole session.", [], Hamstrings, Glutes, Calves),
        Cardio(41, "Cycling", "Ride a bike or a stationary bike at a steady pace.", [Machine], Hamstrings, Glutes, Calves),
        Cardio(42, "Walking", "Walk briskly at a pace that raises your breathing.", [], Hamstrings, Glutes, Calves),

        // Added so bodyweight-only push and pull days have enough exercises to fill
        // (at least 6 each, the Endurance count).
        Strength(43, "Decline push-up", "Feet up on a bench or chair, hands on the floor; lower your chest to the floor and push back up.", Chest, [], Shoulders, Triceps, Core),
        Strength(44, "Diamond push-up", "Hands close together under your chest, thumbs and index fingers touching; lower your chest to your hands and push back up.", Triceps, [], Chest, Shoulders, Core),
        Strength(45, "Plank to downward dog", "From a high plank, push your hips up and back into an upside-down V, then return to the plank.", Shoulders, [], Core, Triceps, UpperBack),
        Strength(46, "Inverted row", "Lie under a sturdy table or a low bar, grip the edge and pull your chest up to it with your body straight.", UpperBack, [], Lats, Biceps, Forearms, Core),
        Strength(47, "Negative pull-up", "Start with your chin over the bar (jump or step up), then lower yourself as slowly as you can.", Lats, [PullUpBar], Biceps, UpperBack, Forearms),

        // #41: dumbbell exercises for quads, chest, lats and glutes, so a
        // dumbbell user's squat and chest slots are not only bodyweight.
        Strength(48, "Goblet squat", "Hold one dumbbell upright against your chest and squat until your thighs are level with the floor, then stand up.", Quads, [Dumbbell], Glutes, Adductors, Core),
        Strength(49, "Dumbbell lunge", "Hold the dumbbells at your sides, step forward and lower your back knee toward the floor, then push back up.", Quads, [Dumbbell], Glutes, Hamstrings, Adductors),
        Strength(50, "Dumbbell bench press", "Lie on a bench, lower the dumbbells to the sides of your chest and press them back up.", Chest, [Dumbbell, Bench], Triceps, Shoulders),
        Strength(51, "Incline dumbbell press", "On a bench set to an incline, lower the dumbbells to your upper chest and press them back up.", Chest, [Dumbbell, Bench], Shoulders, Triceps),
        Strength(52, "Dumbbell floor press", "Lie on the floor, lower the dumbbells until your upper arms touch the floor and press them back up.", Chest, [Dumbbell], Triceps, Shoulders),
        Strength(53, "Dumbbell pullover", "Lie across a bench holding one dumbbell over your chest with both hands; lower it behind your head with slightly bent arms and pull it back.", Lats, [Dumbbell, Bench], Chest, Triceps, Core),
        Strength(54, "Dumbbell hip thrust", "Upper back on a bench, a dumbbell on your hips; drive your hips up and squeeze.", Glutes, [Dumbbell, Bench], Hamstrings, Quads),

        // #41: pull exercises that need no equipment, so bodyweight-only Pull
        // days stay full now that pull-ups, chin-ups and dead hangs need a bar.
        Strength(55, "Prone lat pulldown", "Lie face down with your arms overhead, just off the floor; pull your elbows down to your sides, squeezing your back, then reach overhead again.", Lats, [], UpperBack, Biceps, LowerBack),
        Strength(56, "Towel biceps curl", "Stand on the middle of a towel, hold both ends and curl them up, pressing down with your foot so you curl against it.", Biceps, [], Forearms),
        Strength(57, "Towel wring", "Hold a rolled-up towel in both hands and wring it as hard as you can one way, then the other.", Forearms, [], Biceps),
        Strength(58, "Reverse snow angel", "Lie face down with your arms at your sides, just off the floor; sweep them out and overhead in a wide arc and back, keeping them lifted.", UpperBack, [], Shoulders, LowerBack),
    ];

    /// <summary>
    /// The seeded exercises, all Approved, without their helper muscles or
    /// equipment (the database seeds those separately). Use <see cref="Library"/>
    /// for the full exercises.
    /// </summary>
    public static IReadOnlyList<Exercise> Exercises { get; } =
        [.. Rows.Select(r => r.Exercise)];

    /// <summary>The equipment items of the seeded exercises. Bodyweight exercises have none.</summary>
    public static IReadOnlyList<ExerciseEquipment> Equipment { get; } =
        [.. Rows.SelectMany(r => r.Equipment.Select(e => new ExerciseEquipment { ExerciseId = r.Exercise.Id, Equipment = e }))];

    /// <summary>The helper muscle groups of the seeded exercises.</summary>
    public static IReadOnlyList<ExerciseHelperMuscle> HelperMuscles { get; } =
        [.. Rows.SelectMany(r => r.HelperMuscles.Select(m => new ExerciseHelperMuscle { ExerciseId = r.Exercise.Id, MuscleGroup = m }))];

    /// <summary>
    /// The seeded exercises as the database returns them, with their helper
    /// muscles and equipment filled in: what the plan rules see. New objects,
    /// separate from <see cref="Exercises"/>.
    /// </summary>
    public static IReadOnlyList<Exercise> Library { get; } =
        [.. Rows.Select(r => new Exercise
        {
            Id = r.Exercise.Id,
            Name = r.Exercise.Name,
            Description = r.Exercise.Description,
            Kind = r.Exercise.Kind,
            MuscleGroup = r.Exercise.MuscleGroup,
            Status = r.Exercise.Status,
            HelperMuscles = [.. r.HelperMuscles.Select(m => new ExerciseHelperMuscle { ExerciseId = r.Exercise.Id, MuscleGroup = m })],
            Equipment = [.. r.Equipment.Select(e => new ExerciseEquipment { ExerciseId = r.Exercise.Id, Equipment = e })],
        })];

    /// <summary>The fixed ID of seeded exercise <paramref name="number"/>.</summary>
    public static Guid Id(int number) => new($"5eed0000-0000-4000-8000-{number:D12}");

    private static SeedRow Strength(int number, string name, string description, MuscleGroup main, Equipment[] equipment, params MuscleGroup[] helpers) =>
        Row(number, name, description, ExerciseKind.Strength, main, equipment, helpers);

    // Cardio works the legs mainly, so the main muscle group is Quads.
    private static SeedRow Cardio(int number, string name, string description, Equipment[] equipment, params MuscleGroup[] helpers) =>
        Row(number, name, description, ExerciseKind.Cardio, Quads, equipment, helpers);

    private static SeedRow Row(int number, string name, string description, ExerciseKind kind, MuscleGroup main, Equipment[] equipment, MuscleGroup[] helpers) =>
        new(
            new Exercise
            {
                Id = Id(number),
                Name = name,
                Description = description,
                Kind = kind,
                MuscleGroup = main,
                Status = ExerciseStatus.Approved,
            },
            helpers,
            equipment);

    private sealed record SeedRow(Exercise Exercise, MuscleGroup[] HelperMuscles, Equipment[] Equipment);
}
