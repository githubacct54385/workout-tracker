using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class WorkoutSessionConfiguration : IEntityTypeConfiguration<WorkoutSession>
{
    public void Configure(EntityTypeBuilder<WorkoutSession> builder)
    {
        builder.BelongsToUser(s => s.UserId);

        builder.HasOne<PlanDay>()
            .WithMany()
            .HasForeignKey(s => s.PlanDayId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(s => s.SetLogs)
            .WithOne()
            .HasForeignKey(l => l.WorkoutSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // At most one session per user per day.
        builder.HasIndex(s => new { s.UserId, s.Date }).IsUnique();
    }
}
