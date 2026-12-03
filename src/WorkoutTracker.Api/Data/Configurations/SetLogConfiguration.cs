using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class SetLogConfiguration : IEntityTypeConfiguration<SetLog>
{
    public void Configure(EntityTypeBuilder<SetLog> builder)
    {
        builder.BelongsToUser(l => l.UserId);

        builder.HasOne<Exercise>()
            .WithMany()
            .HasForeignKey(l => l.ExerciseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PlannedExercise>()
            .WithMany()
            .HasForeignKey(l => l.PlannedExerciseId)
            .OnDelete(DeleteBehavior.SetNull);

        // Offline sync asks for a user's sets changed since a point in time.
        builder.HasIndex(l => new { l.UserId, l.UpdatedAt });
    }
}
