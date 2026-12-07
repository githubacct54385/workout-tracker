using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Web.Today;

/// <summary>
/// The body outline drawn for this app (#37), in a 200 x 420 box. Only the
/// left half is listed; the right half is its mirror image. A null muscle is
/// drawn but never colored.
/// </summary>
internal static class BodyShapes
{
    public const string Neck = "M91 47h18l2 17H89z";

    public static readonly string[] Uncolored =
    [
        "M36 214C32 220 30 232 33 240C37 244 43 240 45 232L47 218Z",
        "M77 396L90 396L90 406C86 412 70 413 68 408C70 402 74 400 77 396Z",
        "M72 192C80 200 92 204 99 204L99 218C92 214 80 204 71 202Z",
        "M76 305C82 309 90 309 95 305L93 320C88 323 82 323 78 320Z",
    ];

    public static readonly IReadOnlyList<(MuscleGroup? Muscle, string[] Paths)> Front =
    [
        (null, [
            "M89 58L88 66L72 67C80 62 85 60 89 58Z",
        ]),
        (MuscleGroup.Shoulders, [
            "M70 68C56 68 47 78 47 96C47 104 52 108 56 104C60 94 66 84 76 76C76 72 74 68 70 68Z",
        ]),
        (MuscleGroup.Chest, [
            "M99 74C88 70 78 72 72 80C66 90 63 100 68 108C76 117 92 116 99 110Z",
        ]),
        (MuscleGroup.Biceps, [
            "M55 107C49 112 44 128 44 144C46 150 54 150 58 145C64 132 66 116 63 104C60 102 57 104 55 107Z",
        ]),
        (MuscleGroup.Forearms, [
            "M43 151C38 160 35 186 36 211L47 215C53 196 59 170 57 151C53 155 47 155 43 151Z",
        ]),
        (MuscleGroup.Core, [
            "M99 117C92 120 84 120 78 117L79 127L99 128Z",
            "M99 131L80 130L80 147L99 148Z",
            "M99 151L80 150L79 167L99 168Z",
            "M99 171L79 170C78 182 84 196 99 201Z",
            "M68 113L75 119L77 166L74 189C70 176 70 160 72 150C70 136 68 124 68 113Z",
        ]),
        (MuscleGroup.Quads, [
            "M71 204C64 232 66 276 76 302C84 307 90 305 92 300C94 276 92 244 88 222C84 214 78 208 71 204Z",
        ]),
        (MuscleGroup.Adductors, [
            "M90 213L99 221C99 244 98 266 94 284C94 262 93 238 90 213Z",
        ]),
        (MuscleGroup.Calves, [
            "M77 322C71 338 72 362 77 394L90 394C92 372 95 350 93 322C88 326 82 326 77 322Z",
        ]),
    ];

    public static readonly IReadOnlyList<(MuscleGroup? Muscle, string[] Paths)> Back =
    [
        (MuscleGroup.UpperBack, [
            "M89 58C88 64 80 68 71 69C78 76 82 90 84 100L99 124L99 56Z",
        ]),
        (MuscleGroup.Shoulders, [
            "M70 68C56 68 47 78 47 96C47 104 52 108 56 104C60 94 66 84 76 76C76 72 74 68 70 68Z",
        ]),
        (MuscleGroup.Lats, [
            "M68 96C70 120 76 142 82 158L98 146L98 128L82 104C80 92 78 82 75 78C72 84 69 90 68 96Z",
        ]),
        (MuscleGroup.Triceps, [
            "M55 107C48 116 43 132 44 145C48 151 55 150 59 144C65 130 66 114 63 104C60 102 57 104 55 107Z",
        ]),
        (MuscleGroup.Forearms, [
            "M43 151C38 160 35 186 36 211L47 215C53 196 59 170 57 151C53 155 47 155 43 151Z",
        ]),
        (MuscleGroup.LowerBack, [
            "M99 150L82 162C80 172 79 180 78 186L99 182Z",
        ]),
        (MuscleGroup.Glutes, [
            "M99 186L78 189C70 198 68 214 73 226C82 234 94 232 99 224Z",
        ]),
        (MuscleGroup.Hamstrings, [
            "M72 232C68 252 70 282 76 303C83 307 89 307 92 303C94 282 92 256 90 235C84 238 78 236 72 232Z",
        ]),
        (MuscleGroup.Adductors, [
            "M93 234L99 230C99 248 98 262 95 274C95 260 94 246 93 234Z",
        ]),
        (MuscleGroup.Calves, [
            "M76 322C68 336 69 356 79 370C80 380 80 388 79 394L89 394C89 386 89 378 90 370C97 356 98 336 93 322C88 326 82 326 76 322Z",
        ]),
    ];
}
