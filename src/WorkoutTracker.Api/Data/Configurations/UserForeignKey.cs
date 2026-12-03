using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace WorkoutTracker.Api.Data.Configurations;

internal static class UserForeignKey
{
    /// <summary>
    /// Links a user ID column to AspNetUsers. Deleting the account deletes the row.
    /// </summary>
    public static void BelongsToUser<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, object?>> userId)
        where TEntity : class =>
        builder.HasOne<IdentityUser<Guid>>()
            .WithMany()
            .HasForeignKey(userId)
            .OnDelete(DeleteBehavior.Cascade);
}
