using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>
/// Reads and writes a user's cardio entries. Every method that reads or changes
/// records takes the owner's user ID and only touches that user's.
/// </summary>
public interface ICardioRepository
{
    /// <summary>The user's entries (not deleted) from <paramref name="from"/> to <paramref name="to"/>, by date.</summary>
    Task<List<CardioEntry>> GetBetweenAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>The user's entry with this ID (deleted or not), tracked for <see cref="SaveChangesAsync"/>; null when they have none.</summary>
    Task<CardioEntry?> GetForUpdateAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>Saves a new entry; false (and nothing saved) when any entry already has its ID.</summary>
    Task<bool> TryAddAsync(CardioEntry entry, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class CardioRepository(AppDbContext db) : ICardioRepository
{
    public Task<List<CardioEntry>> GetBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        db.CardioEntries
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.DeletedAt == null && c.Date >= from && c.Date <= to)
            .OrderBy(c => c.Date)
            .ThenBy(c => c.Type)
            .ToListAsync(cancellationToken);

    public Task<CardioEntry?> GetForUpdateAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.CardioEntries.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);

    public async Task<bool> TryAddAsync(CardioEntry entry, CancellationToken cancellationToken)
    {
        db.CardioEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            db.Entry(entry).State = EntityState.Detached;
            if (await db.CardioEntries.AnyAsync(c => c.Id == entry.Id, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
