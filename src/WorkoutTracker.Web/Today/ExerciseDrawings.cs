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
            ["Goblet squat"] =
            [
                new("Start", "Side view: standing tall, holding one dumbbell upright against the chest.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M134 201L146 200C154 202 159 205 159 207L134 207Z"),
                    (Body, "M134 161L136 201C136 206 144 206 144 201L148 161C148 152 134 152 134 161Z"),
                    (Body, "M129 121L135 161C135 170 148 169 147 161L151 121C151 106 129 107 129 121Z"),
                    (Main, "M140 124C126 130 127 155 141 160C139 149 139 135 140 124Z"),
                    (Helper, "M140 123C148 126 148 141 141 145C141 138 141 129 140 123Z"),
                    (Body, "M151 121L156 74C157 55 129 54 128 72L129 121C128 135 151 136 151 121Z"),
                    (Helper, "M127 115L128 124C129 135 145 134 144 123L144 114C143 103 126 104 127 115Z"),
                    (Helper, "M140 115C155 112 156 92 141 87C143 96 142 107 140 115Z"),
                    (Body, "M147 73L148 51C148 45 138 44 138 51L137 73C137 79 147 80 147 73Z"),
                    (Body, "M132 51a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Iron, "M163 82h6v24h-6Z"),
                    (Iron, "M157 104h18a4 4 0 0 1 0 9h-18a4 4 0 0 1 0-9Z"),
                    (Body, "M136 75L146 102C147 108 156 105 154 100L148 71C146 63 133 67 136 75Z"),
                    (Body, "M154 104L168 84C171 81 166 77 164 80L146 98C142 103 150 109 154 104Z"),
                    (Body, "M134 76a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M157 73h18a4 4 0 0 1 0 9h-18a4 4 0 0 1 0-9Z"),
                ]),
                new("Squat", "Side view: squatting with thighs level with the floor, chest up and the dumbbell still against it.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M134 201L146 200C154 202 159 205 159 207L134 207Z"),
                    (Body, "M155 162L137 199C134 203 141 208 143 203L167 170C172 162 160 155 155 162Z"),
                    (Body, "M121 175L161 172C169 173 170 160 161 160L123 153C108 152 107 174 121 175Z"),
                    (Main, "M125 164C130 178 154 179 160 166C149 167 135 166 125 164Z"),
                    (Helper, "M124 164C127 157 143 158 145 165C139 164 130 164 124 164Z"),
                    (Body, "M133 169L154 126C161 109 136 98 128 114L111 159C105 173 127 182 133 169Z"),
                    (Helper, "M112 154L109 163C106 173 122 177 125 168L128 159C131 148 115 143 112 154Z"),
                    (Helper, "M124 159C140 161 147 143 135 133C134 142 129 152 124 159Z"),
                    (Body, "M146 121L149 99C150 93 140 91 139 97L136 119C135 126 145 127 146 121Z"),
                    (Body, "M133 98a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Iron, "M163 130h6v24h-6Z"),
                    (Iron, "M157 152h18a4 4 0 0 1 0 9h-18a4 4 0 0 1 0-9Z"),
                    (Body, "M135 121L143 152C144 158 153 156 152 150L148 119C146 110 133 113 135 121Z"),
                    (Body, "M151 154L168 132C171 129 167 125 164 128L143 148C139 152 146 159 151 154Z"),
                    (Body, "M133 123a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M157 121h18a4 4 0 0 1 0 9h-18a4 4 0 0 1 0-9Z"),
                ]),
            ],
            ["Dumbbell Romanian deadlift"] =
            [
                new("Start", "Side view: standing tall with the dumbbells in front of the thighs.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M138 201L150 200C158 202 163 205 163 207L138 207Z"),
                    (Body, "M138 161L140 201C140 206 148 206 148 201L152 161C152 152 138 152 138 161Z"),
                    (Body, "M132 122L139 161C139 170 152 169 151 161L154 120C153 106 131 107 132 122Z"),
                    (Main, "M143 125C160 129 161 153 145 159C146 149 146 135 143 125Z"),
                    (Body, "M154 121L159 74C160 55 132 54 131 72L132 121C131 135 154 136 154 121Z"),
                    (Helper, "M130 115L131 124C132 135 148 134 147 123L147 114C146 103 129 104 130 115Z"),
                    (Helper, "M143 114C126 110 127 92 144 89C142 97 141 107 143 114Z"),
                    (Body, "M150 73L151 51C151 45 141 44 141 51L140 73C140 79 150 80 150 73Z"),
                    (Body, "M135 51a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M139 73L142 103C142 109 151 109 150 103L151 73C151 64 138 65 139 73Z"),
                    (Helper, "M141 103L144 133C144 137 150 137 150 133L151 103C151 96 141 97 141 103Z"),
                    (Body, "M136 76a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M136 133a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M144 133a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
                new("Hinge", "Side view: hips pushed back, knees slightly bent and back flat, with the dumbbells just below the knees.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M138 201L150 200C158 202 163 205 163 207L138 207Z"),
                    (Body, "M133 164L140 201C141 207 149 206 148 201L147 162C146 153 132 155 133 164Z"),
                    (Body, "M108 131L134 166C139 174 150 167 146 160L128 119C120 107 101 118 108 131Z"),
                    (Main, "M120 129C137 126 150 148 139 161C135 151 128 138 120 129Z"),
                    (Body, "M121 136L168 128C186 124 179 97 162 101L115 114C101 117 106 140 121 136Z"),
                    (Helper, "M120 111L112 114C102 118 107 133 117 129L126 127C136 123 130 107 120 111Z"),
                    (Helper, "M125 124C124 106 141 102 149 118C141 118 131 120 125 124Z"),
                    (Body, "M166 119L187 112C193 110 190 100 184 102L163 110C157 112 160 121 166 119Z"),
                    (Body, "M175 107a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M158 115L161 145C162 150 171 150 170 144L171 114C171 106 158 106 158 115Z"),
                    (Helper, "M161 145L164 174C164 178 170 178 170 174L171 144C171 138 161 138 161 145Z"),
                    (Body, "M156 117a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M156 174a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M164 174a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
            ],
            ["Dumbbell bent-over row"] =
            [
                new("Start", "Side view: hinged forward with a flat back and knees bent, arms hanging straight with the dumbbells.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M134 201L146 200C154 202 159 205 159 207L134 207Z"),
                    (Body, "M145 161L136 200C135 205 142 207 144 202L159 165C161 156 148 152 145 161Z"),
                    (Body, "M114 137L147 167C153 174 162 165 157 159L130 123C121 112 104 127 114 137Z"),
                    (Body, "M128 140L170 116C186 107 171 83 155 93L116 120C103 128 115 148 128 140Z"),
                    (Body, "M119 116L112 122C104 128 114 141 122 134L130 129C138 122 128 109 119 116Z"),
                    (Helper, "M124 129C118 115 127 109 137 121C132 122 127 125 124 129Z"),
                    (Helper, "M136 121C130 106 140 99 151 112C146 113 139 117 136 121Z"),
                    (Main, "M147 114C138 94 150 86 164 104C158 104 151 109 147 114Z"),
                    (Body, "M165 109L184 98C190 95 185 86 180 90L160 100C155 103 159 112 165 109Z"),
                    (Body, "M171 94a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Helper, "M156 105L160 135C161 141 170 140 169 134L169 104C169 96 156 97 156 105Z"),
                    (Helper, "M160 135L164 166C164 170 170 169 170 165L170 134C169 128 159 128 160 135Z"),
                    (Body, "M154 108a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M155 166a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Body, "M164 166a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
                new("Pull", "Side view: hinged forward, elbows pulled back and the dumbbells at the ribs.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M134 201L146 200C154 202 159 205 159 207L134 207Z"),
                    (Body, "M145 161L136 200C135 205 142 207 144 202L159 165C161 156 148 152 145 161Z"),
                    (Body, "M114 137L147 167C153 174 162 165 157 159L130 123C121 112 104 127 114 137Z"),
                    (Body, "M128 140L170 116C186 107 171 83 155 93L116 120C103 128 115 148 128 140Z"),
                    (Body, "M119 116L112 122C104 128 114 141 122 134L130 129C138 122 128 109 119 116Z"),
                    (Helper, "M124 129C118 115 127 109 137 121C132 122 127 125 124 129Z"),
                    (Helper, "M136 121C130 106 140 99 151 112C146 113 139 117 136 121Z"),
                    (Main, "M147 114C138 94 150 86 164 104C158 104 151 109 147 114Z"),
                    (Body, "M165 109L184 98C190 95 185 86 180 90L160 100C155 103 159 112 165 109Z"),
                    (Body, "M171 94a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Helper, "M164 98L135 94C129 93 127 102 133 103L161 111C170 113 172 100 164 98Z"),
                    (Helper, "M129 100L141 130C142 133 148 131 147 128L138 97C136 91 127 94 129 100Z"),
                    (Body, "M151 104a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M132 129a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Body, "M141 129a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
            ],
            ["Dumbbell floor press"] =
            [
                new("Start", "Side view: lying on the floor with knees bent, upper arms on the floor and the dumbbells above the elbows.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M198 201L210 200C218 202 223 205 223 207L198 207Z"),
                    (Body, "M178 165L200 203C203 207 210 204 208 199L190 159C186 151 174 157 178 165Z"),
                    (Body, "M158 202L188 167C195 161 186 151 180 157L142 186C132 196 147 212 158 202Z"),
                    (Body, "M151 183L101 176C83 175 81 203 99 204L149 205C164 207 166 184 151 183Z"),
                    (Body, "M144 207L153 206C163 206 163 190 152 190L143 190C132 190 133 207 144 207Z"),
                    (Main, "M100 190C106 167 127 168 130 192C121 189 109 188 100 190Z"),
                    (Body, "M62 193a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Helper, "M97 196L122 206C127 209 131 201 126 198L103 184C95 180 90 192 97 196Z"),
                    (Body, "M129 201L123 168C123 164 117 164 117 168L119 203C120 209 130 208 129 201Z"),
                    (Helper, "M94 191a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M108 168a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Body, "M117 168a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
                new("Press", "Side view: lying on the floor with arms straight, holding the dumbbells above the chest.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Body, "M198 201L210 200C218 202 223 205 223 207L198 207Z"),
                    (Body, "M178 165L200 203C203 207 210 204 208 199L190 159C186 151 174 157 178 165Z"),
                    (Body, "M158 202L188 167C195 161 186 151 180 157L142 186C132 196 147 212 158 202Z"),
                    (Body, "M151 183L101 176C83 175 81 203 99 204L149 205C164 207 166 184 151 183Z"),
                    (Body, "M144 207L153 206C163 206 163 190 152 190L143 190C132 190 133 207 144 207Z"),
                    (Main, "M100 190C106 167 127 168 130 192C121 189 109 188 100 190Z"),
                    (Body, "M62 193a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Helper, "M106 190L105 159C106 153 97 153 97 159L94 190C93 198 106 199 106 190Z"),
                    (Body, "M106 159L105 125C105 121 99 121 99 125L96 159C96 165 106 166 106 159Z"),
                    (Helper, "M91 187a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M90 125a12 12 0 1 0 24 0a12 12 0 1 0-24 0Z"),
                    (Body, "M99 125a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
            ],
            ["Dumbbell shoulder press"] =
            [
                new("Start", "Side view: sitting upright on a bench with the dumbbells at shoulder height.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Bench, "M108 176H118V207H108Z M142 176H152V207H142Z"),
                    (Bench, "M100 169H160a5 5 0 0 1 0 10H100a5 5 0 0 1 0-10Z"),
                    (Body, "M167 201L179 200C187 202 192 205 192 207L167 207Z"),
                    (Body, "M164 160L169 201C169 206 177 206 177 201L178 160C178 151 164 151 164 160Z"),
                    (Body, "M127 169L171 166C179 167 180 154 171 154L129 147C114 146 113 168 127 169Z"),
                    (Body, "M140 158L142 108C142 90 114 90 114 108L116 158C116 173 140 173 140 158Z"),
                    (Body, "M115 153L116 162C117 172 133 170 132 160L131 151C130 140 113 142 115 153Z"),
                    (Helper, "M128 130C110 127 110 110 128 107C126 114 126 123 128 130Z"),
                    (Body, "M133 108L133 86C133 80 123 80 123 86L123 108C123 114 133 114 133 108Z"),
                    (Body, "M117 86a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Helper, "M122 111L139 137C142 142 150 138 147 133L134 105C130 97 118 104 122 111Z"),
                    (Body, "M148 136L151 101C152 98 146 97 145 101L138 134C137 141 147 142 148 136Z"),
                    (Main, "M120 111a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M137 101a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M145 101a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
                new("Press", "Side view: sitting upright on a bench with arms straight overhead.",
                [
                    (Bench, "M44 207H260a3 3 0 0 1 0 6H44a3 3 0 0 1 0-6Z"),
                    (Bench, "M108 176H118V207H108Z M142 176H152V207H142Z"),
                    (Bench, "M100 169H160a5 5 0 0 1 0 10H100a5 5 0 0 1 0-10Z"),
                    (Body, "M167 201L179 200C187 202 192 205 192 207L167 207Z"),
                    (Body, "M164 160L169 201C169 206 177 206 177 201L178 160C178 151 164 151 164 160Z"),
                    (Body, "M127 169L171 166C179 167 180 154 171 154L129 147C114 146 113 168 127 169Z"),
                    (Body, "M140 158L142 108C142 90 114 90 114 108L116 158C116 173 140 173 140 158Z"),
                    (Body, "M115 153L116 162C117 172 133 170 132 160L131 151C130 140 113 142 115 153Z"),
                    (Helper, "M128 130C110 127 110 110 128 107C126 114 126 123 128 130Z"),
                    (Body, "M133 108L133 86C133 80 123 80 123 86L123 108C123 114 133 114 133 108Z"),
                    (Body, "M117 86a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Helper, "M134 111L144 82C146 76 138 73 136 78L122 105C119 113 131 118 134 111Z"),
                    (Body, "M145 80L144 48C144 44 138 44 138 48L135 80C135 86 145 87 145 80Z"),
                    (Main, "M120 105a9 9 0 1 0 18 0a9 9 0 1 0-18 0Z"),
                    (Iron, "M130 48a11 11 0 1 0 22 0a11 11 0 1 0-22 0Z"),
                    (Body, "M138 48a3 3 0 1 0 6 0a3 3 0 1 0-6 0Z"),
                ]),
            ],
        };

    public static IReadOnlyList<ExercisePose> For(string? exercise) =>
        exercise is not null && ByName.TryGetValue(exercise, out var poses) ? poses : [];
}
