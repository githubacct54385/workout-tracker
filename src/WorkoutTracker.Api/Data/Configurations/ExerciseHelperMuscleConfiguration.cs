using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Api.Data.Seed;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class ExerciseHelperMuscleConfiguration : IEntityTypeConfiguration<ExerciseHelperMuscle>
{
    public void Configure(EntityTypeBuilder<ExerciseHelperMuscle> builder)
    {
        // An exercise lists each helper muscle group at most once.
        builder.HasKey(h => new { h.ExerciseId, h.MuscleGroup });

        builder.HasData(ExerciseSeed.HelperMuscles);
    }
}
