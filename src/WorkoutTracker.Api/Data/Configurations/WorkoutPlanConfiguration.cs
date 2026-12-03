using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class WorkoutPlanConfiguration : IEntityTypeConfiguration<WorkoutPlan>
{
    public void Configure(EntityTypeBuilder<WorkoutPlan> builder)
    {
        builder.BelongsToUser(p => p.UserId);

        builder.HasMany(p => p.Days)
            .WithOne()
            .HasForeignKey(d => d.WorkoutPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Finds a user's current plan (EndedOn is null).
        builder.HasIndex(p => new { p.UserId, p.EndedOn });
    }
}
