namespace WorkoutTracker.Web.Today;

/// <summary>
/// What the user picked on a weight suggestion: a weight in pounds, or for a
/// bodyweight exercise, reps per set. It becomes today's weight (or reps) in
/// the set logger.
/// </summary>
/// <param name="WeightLb">The weight in pounds; null for bodyweight.</param>
/// <param name="Reps">Reps per set for bodyweight; null otherwise.</param>
public sealed record SuggestionChoice(decimal? WeightLb, int? Reps);
