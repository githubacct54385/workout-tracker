namespace WorkoutTracker.Shared.Models;

/// <summary>Whether an exercise is done in sets or as cardio.</summary>
public enum ExerciseKind
{
    Strength,
    Cardio,
}

/// <summary>
/// Review status of an exercise. Seeded exercises are Approved; user
/// submissions start as Pending until the maintainer reviews them.
/// </summary>
public enum ExerciseStatus
{
    Pending,
    Approved,
    Rejected,
}

/// <summary>Main muscle group an exercise works. Used by the plan rules.</summary>
public enum MuscleGroup
{
    Chest,
    Back,
    Shoulders,
    Biceps,
    Triceps,
    Core,
    Quads,
    Hamstrings,
    Glutes,
    Calves,
    FullBody,
}

/// <summary>Equipment an exercise needs. None means bodyweight only.</summary>
public enum Equipment
{
    None,
    Dumbbell,
    Barbell,
    Kettlebell,
    Machine,
    Cable,
    ResistanceBand,
}

/// <summary>The goal a user picks; the plan rules build the plan around it.</summary>
public enum PlanFocus
{
    Strength,
    Muscle,
    Endurance,
    General,
}

/// <summary>Types of cardio a user can log.</summary>
public enum CardioType
{
    Running,
    Cycling,
    Walking,
}

/// <summary>Unit for showing weights. Weights are always stored in pounds.</summary>
public enum WeightUnit
{
    Lb,
    Kg,
}

/// <summary>Unit for showing distances. Distances are always stored in miles.</summary>
public enum DistanceUnit
{
    Miles,
    Km,
}
