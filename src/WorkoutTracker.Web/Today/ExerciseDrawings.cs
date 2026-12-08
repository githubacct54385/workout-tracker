namespace WorkoutTracker.Web.Today;

/// <summary>One position of an exercise: its shapes, each with the CSS class that colors it.</summary>
internal sealed record ExercisePose(string Label, string Description, IReadOnlyList<(string Css, string Path)> Shapes);

/// <summary>
/// Side-view drawings of exercises (#62), in a 240 x 180 box starting at (32, 36),
/// in the muscle map's style. An exercise not listed here has no drawing.
/// </summary>
internal static class ExerciseDrawings
{
    private const string Body = "heat-none";
    private const string Main = "heat-main";
    private const string Helper = "heat-moderate";
    private const string Bench = "drawing-bench";
    private const string Iron = "drawing-iron";

    // Everything that does not move: bench, head, trunk and legs, lying with the head to the left.
    private static readonly (string, string)[] LyingOnBench =
    [
        (Bench, "M58 166H68V208H58Z M184 166H194V208H184Z"),
        (Bench, "M46 156H204a6 6 0 0 1 0 12H46a6 6 0 0 1 0-12Z"),
        (Body, "M41 141a15 14 0 1 0 30 0a15 14 0 1 0-30 0Z"),
        (Body, "M69 137L84 135L86 156L69 152Z"),
        (Body, "M80 145C104 150 140 147 168 145L168 156L82 156Z"),
        (Main, "M82 146C86 129 104 123 122 127C129 130 132 139 130 148C114 151 96 151 82 146Z"),
        (Body, "M131 131C142 132 154 135 164 137L165 147L132 149Z"),
        (Body, "M166 137C178 134 192 139 192 148C191 154 184 156 176 156L167 156Z"),
        (Body, "M178 138L226 119C236 117 244 128 236 136L190 154C182 155 176 146 178 138Z"),
        (Body, "M229 134C234 127 243 129 243 137L254 198L244 199L231 148Z"),
        (Body, "M243 199L255 198C263 200 268 204 268 208L243 208Z"),
    ];

    private static readonly Dictionary<string, IReadOnlyList<ExercisePose>> ByName =
        new()
        {
            ["Dumbbell bench press"] =
            [
                new("Start", "Side view: lying on a flat bench, feet on the floor, elbows bent below the chest and the dumbbells just above it.",
                [
                    .. LyingOnBench,
                    (Helper, "M86 143L101 133L124 164C127 172 118 178 112 172Z"),
                    (Body, "M111 171L124 167L112 117L102 119Z"),
                    (Helper, "M83 139a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Iron, "M93 113a13 13 0 1 0 26 0a13 13 0 1 0-26 0Z"),
                    (Body, "M102 113a4 4 0 1 0 8 0a4 4 0 1 0-8 0Z"),
                ]),
                new("Press", "Side view: lying on the bench with arms straight, holding the dumbbells above the chest.",
                [
                    .. LyingOnBench,
                    (Helper, "M85 139L89 100C91 94 101 94 103 100L103 139Z"),
                    (Body, "M90 100L102 100L101 63L93 63Z"),
                    (Helper, "M83 139a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Iron, "M84 57a13 13 0 1 0 26 0a13 13 0 1 0-26 0Z"),
                    (Body, "M93 57a4 4 0 1 0 8 0a4 4 0 1 0-8 0Z"),
                ]),
            ],
        };

    public static IReadOnlyList<ExercisePose> For(string? exercise) =>
        exercise is not null && ByName.TryGetValue(exercise, out var poses) ? poses : [];
}
