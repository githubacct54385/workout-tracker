using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>One-time invite codes: creating them, and signing up with one.</summary>
public sealed class InviteService(
    IInviteCodeRepository codes,
    UserManager<IdentityUser<Guid>> userManager,
    TimeProvider clock)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    // No 0, O, 1 or I, which are easy to mix up when typing a code.
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    private const int Length = 12;

    /// <summary>Returns the new code, which can't be shown again.</summary>
    public async Task<string> CreateAsync(string? note, CancellationToken cancellationToken)
    {
        var code = RandomNumberGenerator.GetString(Alphabet, Length);
        var now = clock.GetUtcNow();
        await codes.AddAsync(
            new InviteCode
            {
                Id = Guid.NewGuid(),
                CodeHash = Hash(code),
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedAt = now,
                ExpiresAt = now + Lifetime,
            },
            cancellationToken);
        return $"{code[..4]}-{code[4..8]}-{code[8..]}";
    }

    public async Task<IReadOnlyList<InviteResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return (await codes.ListAsync(cancellationToken))
            .Select(c => new InviteResponse(
                c.Id,
                c.Note,
                c.CreatedAt,
                c.UsedAt is not null ? InviteStatus.Used : c.ExpiresAt > now ? InviteStatus.Unused : InviteStatus.Expired))
            .ToList();
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        codes.DeleteUnusedAsync(id, cancellationToken);

    /// <summary>
    /// Creates the account if the code is good, using up the code. Returns null if
    /// the code is no good. A refused email or password leaves the code unused.
    /// </summary>
    public async Task<IdentityResult?> RegisterAsync(
        IdentityUser<Guid> user, string password, string code, CancellationToken cancellationToken)
    {
        // Rolled back unless the account is created.
        await using var transaction = await codes.BeginTransactionAsync(cancellationToken);
        if (await codes.ClaimAsync(Hash(code), clock.GetUtcNow(), cancellationToken) is not { } id)
        {
            return null;
        }

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await codes.SetUsedByAsync(id, user.Id, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    // The codes are long and random, so a plain hash is enough: there is nothing to guess from.
    private static string Hash(string code)
    {
        var typed = new string(code.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(typed)));
    }
}
