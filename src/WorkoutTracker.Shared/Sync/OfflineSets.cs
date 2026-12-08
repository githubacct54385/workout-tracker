using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Shared.Sync;

/// <summary>The rules for sets saved while offline.</summary>
public static class OfflineSets
{
    /// <summary>The most recent save wins; a save no newer than what's stored is ignored.</summary>
    public static bool Wins(DateTimeOffset incoming, DateTimeOffset stored) => incoming > stored;

    /// <summary>Adds one save to the queue, replacing an earlier save of the same set.</summary>
    public static IReadOnlyList<SyncSetDto> Enqueue(IReadOnlyList<SyncSetDto> queue, SyncSetDto save)
    {
        var earlier = queue.FirstOrDefault(s => s.Id == save.Id);
        if (earlier is null)
        {
            return [.. queue, save];
        }

        // A change to a set not yet sent keeps what only the first save knew.
        var merged = save with { PlannedExerciseId = earlier.PlannedExerciseId, CompletedAt = earlier.CompletedAt, Date = earlier.Date, ExerciseId = earlier.ExerciseId };
        return [.. queue.Select(s => s.Id == save.Id ? merged : s)];
    }

    /// <summary>Today's workout as it will look once the queued saves are synced.</summary>
    public static TodayDto Apply(TodayDto today, IReadOnlyList<SyncSetDto> queue)
    {
        if (queue.Count == 0 || today.IsRestDay)
        {
            return today;
        }

        var exercises = today.Exercises.Select(exercise =>
        {
            var sets = exercise.LoggedSets.ToList();
            var before = 0;
            foreach (var save in queue.Where(s => s.Date == today.Date))
            {
                var index = sets.FindIndex(s => s.Id == save.Id);
                if (save.DeletedAt is not null)
                {
                    if (index >= 0)
                    {
                        sets.RemoveAt(index);
                    }
                }
                else if (index >= 0)
                {
                    sets[index] = sets[index] with { Reps = save.Reps, WeightLb = save.WeightLb };
                }
                else if (save.PlannedExerciseId == exercise.PlannedExerciseId
                    && save.ExerciseId is { } done && done != exercise.ExerciseId)
                {
                    // Done before the exercise was swapped.
                    before++;
                }
                else if (save.PlannedExerciseId == exercise.PlannedExerciseId)
                {
                    var number = sets.Count == 0 ? 1 : sets.Max(s => s.SetNumber) + 1;
                    sets.Add(new LoggedSetDto(save.Id, number, save.Reps, save.WeightLb));
                }
            }

            before = Math.Min(before, exercise.Sets);
            return exercise with
            {
                LoggedSets = sets,
                Sets = exercise.Sets - before,
                EarlierSets = exercise.EarlierSets + before,
                IsDone = sets.Count >= exercise.Sets - before,
                Suggestion = sets.Count == 0 ? exercise.Suggestion : null,
                MissedRepsLastTime = sets.Count == 0 && exercise.MissedRepsLastTime,
            };
        }).ToList();

        var complete = exercises.Count > 0 && exercises.All(e => e.IsDone);
        return today with
        {
            Exercises = exercises,
            SetsDone = exercises.Sum(e => Math.Min(e.LoggedSets.Count, e.Sets) + e.EarlierSets),
            IsComplete = complete,
            Finish = complete ? today.Finish : null,
        };
    }
}
