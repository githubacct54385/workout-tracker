using System.Text.Json.Serialization;

namespace WorkoutTracker.Shared.Models;

/// <summary>Whether an exercise is done in sets or as cardio.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExerciseKind>))]
public enum ExerciseKind
{
    Strength,
    Cardio,
}

/// <summary>
/// Review status of an exercise. Seeded exercises are Approved; user
/// submissions start as Pending until the maintainer reviews them.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExerciseStatus>))]
public enum ExerciseStatus
{
    Pending,
    Approved,
    Rejected,
}

/// <summary>
/// A muscle group, as the plan rules and the body diagram use it. An exercise
/// has one main muscle group and can have helper muscle groups.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<MuscleGroup>))]
public enum MuscleGroup
{
    Chest,
    UpperBack,
    Lats,
    LowerBack,
    Shoulders,
    Biceps,
    Triceps,
    Forearms,
    Core,
    Quads,
    Hamstrings,
    Glutes,
    Adductors,
    Calves,

    /// <summary>Works the whole body; the body diagram colors every muscle lightly.</summary>
    FullBody,
}

/// <summary>
/// A piece of equipment. An exercise lists every item it needs; an exercise
/// with no items is bodyweight. None also means bodyweight, but is never
/// stored as an item.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Equipment>))]
public enum Equipment
{
    None,
    Dumbbell,
    Barbell,
    Kettlebell,
    Machine,
    Cable,
    ResistanceBand,

    /// <summary>A flat bench you can press from; it also covers incline exercises.</summary>
    Bench,
    SquatRack,
    PullUpBar,
}

/// <summary>The goal a user picks; the plan rules build the plan around it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PlanFocus>))]
public enum PlanFocus
{
    Strength,
    Muscle,
    Endurance,
    General,
}

/// <summary>Types of cardio a user can log.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CardioType>))]
public enum CardioType
{
    Running,
    Cycling,
    Walking,
}

/// <summary>Unit for showing weights. Weights are always stored in pounds.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WeightUnit>))]
public enum WeightUnit
{
    Lb,
    Kg,
}

/// <summary>Unit for showing distances. Distances are always stored in miles.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DistanceUnit>))]
public enum DistanceUnit
{
    Miles,
    Km,
}
