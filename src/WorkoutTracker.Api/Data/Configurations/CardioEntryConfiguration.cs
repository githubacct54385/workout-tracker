using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data.Configurations;

public sealed class CardioEntryConfiguration : IEntityTypeConfiguration<CardioEntry>
{
    public void Configure(EntityTypeBuilder<CardioEntry> builder)
    {
        builder.HasIndex(c => new { c.UserId, c.Date });
    }
}
