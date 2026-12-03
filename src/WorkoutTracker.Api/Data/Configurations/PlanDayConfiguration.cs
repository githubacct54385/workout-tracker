using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class PlanDayConfiguration : IEntityTypeConfiguration<PlanDay>
{
    public void Configure(EntityTypeBuilder<PlanDay> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(50);

        builder.HasMany(d => d.Exercises)
            .WithOne()
            .HasForeignKey(e => e.PlanDayId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => new { d.WorkoutPlanId, d.DayOfWeek }).IsUnique();
    }
}
