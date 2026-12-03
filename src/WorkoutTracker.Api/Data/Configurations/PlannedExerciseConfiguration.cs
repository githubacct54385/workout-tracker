using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class PlannedExerciseConfiguration : IEntityTypeConfiguration<PlannedExercise>
{
    public void Configure(EntityTypeBuilder<PlannedExercise> builder)
    {
        builder.HasOne<Exercise>()
            .WithMany()
            .HasForeignKey(e => e.ExerciseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.PlanDayId, e.Order }).IsUnique();
    }
}
