using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Repositories;

/// <summary>Data access for invite codes.</summary>
public interface IInviteCodeRepository
{
    Task<List<InviteCode>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(InviteCode code, CancellationToken cancellationToken);

    /// <summary>Removes an unused code. False if there is none with that ID.</summary>
    Task<bool> DeleteUnusedAsync(Guid id, CancellationToken cancellationToken);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Marks an unused, unexpired code as used, in one statement so two sign-ups
    /// can't both take it. Returns its ID, or null if the code is no good.
    /// </summary>
    Task<Guid?> ClaimAsync(string codeHash, DateTimeOffset now, CancellationToken cancellationToken);

    Task SetUsedByAsync(Guid id, Guid userId, CancellationToken cancellationToken);
}

public sealed class InviteCodeRepository(AppDbContext db) : IInviteCodeRepository
{
    public Task<List<InviteCode>> ListAsync(CancellationToken cancellationToken) =>
        db.InviteCodes.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(cancellationToken);

    public async Task AddAsync(InviteCode code, CancellationToken cancellationToken)
    {
        db.InviteCodes.Add(code);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteUnusedAsync(Guid id, CancellationToken cancellationToken) =>
        await db.InviteCodes.Where(c => c.Id == id && c.UsedAt == null).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        db.Database.BeginTransactionAsync(cancellationToken);

    public async Task<Guid?> ClaimAsync(string codeHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var claimed = await db.InviteCodes
            .Where(c => c.CodeHash == codeHash && c.UsedAt == null && c.ExpiresAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.UsedAt, now), cancellationToken);
        return claimed == 0
            ? null
            : await db.InviteCodes.Where(c => c.CodeHash == codeHash).Select(c => c.Id).SingleAsync(cancellationToken);
    }

    public Task SetUsedByAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        db.InviteCodes.Where(c => c.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.UsedByUserId, userId), cancellationToken);
}
