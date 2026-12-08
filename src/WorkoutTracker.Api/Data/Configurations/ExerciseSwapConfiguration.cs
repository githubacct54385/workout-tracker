using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class ExerciseSwapConfiguration : IEntityTypeConfiguration<ExerciseSwap>
{
    public void Configure(EntityTypeBuilder<ExerciseSwap> builder)
    {
        builder.BelongsToUser(s => s.UserId);

        builder.HasOne<Exercise>()
            .WithMany()
            .HasForeignKey(s => s.ExerciseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PlannedExercise>()
            .WithMany()
            .HasForeignKey(s => s.PlannedExerciseId)
            .OnDelete(DeleteBehavior.Cascade);

        // One swap per exercise per day.
        builder.HasIndex(s => new { s.UserId, s.Date, s.PlannedExerciseId }).IsUnique();
    }
}
