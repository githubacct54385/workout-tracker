using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Api.Data.Seed;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class ExerciseEquipmentConfiguration : IEntityTypeConfiguration<ExerciseEquipment>
{
    public void Configure(EntityTypeBuilder<ExerciseEquipment> builder)
    {
        // An exercise lists each item at most once. No rows means bodyweight.
        builder.ToTable("ExerciseEquipment");
        builder.HasKey(e => new { e.ExerciseId, e.Equipment });

        builder.HasData(ExerciseSeed.Equipment);
    }
}
