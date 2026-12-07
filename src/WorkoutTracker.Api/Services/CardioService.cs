using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

public enum CardioOutcome
{
    Ok,
    Created,
    Invalid,
    NotFound,
    Conflict,
}

public sealed record CardioResult(CardioOutcome Outcome, CardioEntryDto? Entry = null, string? Error = null);

/// <summary>The signed-in user's cardio log (#22).</summary>
public sealed class CardioService(
    ICardioRepository cardio,
    ICurrentUser currentUser,
    IUserClock clock,
    TimeProvider time)
{
    public async Task<IReadOnlyList<CardioEntryDto>> GetBetweenAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        [.. (await cardio.GetBetweenAsync(currentUser.Id, from, to, cancellationToken)).Select(ToDto)];

    public async Task<CardioResult> LogAsync(CardioRequest request, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
        {
            return new CardioResult(CardioOutcome.Invalid, Error: "The entry needs an ID.");
        }

        if (Check(request) is { } error)
        {
            return new CardioResult(CardioOutcome.Invalid, Error: error);
        }

        var entry = new CardioEntry { Id = request.Id, UserId = currentUser.Id };
        Apply(entry, request);
        if (await cardio.TryAddAsync(entry, cancellationToken))
        {
            return new CardioResult(CardioOutcome.Created, ToDto(entry));
        }

        // The same request again is safe; an ID that belongs to someone else is refused.
        return await cardio.GetForUpdateAsync(currentUser.Id, request.Id, cancellationToken) is { } existing
            ? new CardioResult(CardioOutcome.Ok, ToDto(existing))
            : new CardioResult(CardioOutcome.Conflict, Error: "That ID is already used.");
    }

    public async Task<CardioResult> EditAsync(Guid id, CardioRequest request, CancellationToken cancellationToken)
    {
        var entry = await cardio.GetForUpdateAsync(currentUser.Id, id, cancellationToken);
        if (entry is null || entry.DeletedAt is not null)
        {
            return new CardioResult(CardioOutcome.NotFound);
        }

        if (Check(request) is { } error)
        {
            return new CardioResult(CardioOutcome.Invalid, Error: error);
        }

        Apply(entry, request);
        await cardio.SaveChangesAsync(cancellationToken);
        return new CardioResult(CardioOutcome.Ok, ToDto(entry));
    }

    /// <summary>Deletes an entry, keeping its row so the deletion can sync.</summary>
    public async Task<CardioResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entry = await cardio.GetForUpdateAsync(currentUser.Id, id, cancellationToken);
        if (entry is null)
        {
            return new CardioResult(CardioOutcome.NotFound);
        }

        if (entry.DeletedAt is null)
        {
            entry.DeletedAt = entry.UpdatedAt = time.GetUtcNow();
            await cardio.SaveChangesAsync(cancellationToken);
        }

        return new CardioResult(CardioOutcome.Ok);
    }

    private string? Check(CardioRequest request) =>
        !Enum.IsDefined(request.Type) ? "Choose running, cycling or walking."
        : request.DurationMinutes is < 1 or > CardioLimits.MaxMinutes ? $"Enter between 1 and {CardioLimits.MaxMinutes} minutes."
        : request.DistanceMiles is < 0 or > CardioLimits.MaxMiles ? "The distance can't be negative or farther than 1,000 miles."
        : request.Date > clock.Today ? "The date can't be in the future."
        : null;

    private void Apply(CardioEntry entry, CardioRequest request)
    {
        entry.Date = request.Date;
        entry.Type = request.Type;
        entry.DurationMinutes = request.DurationMinutes;
        entry.DistanceMiles = request.DistanceMiles;
        entry.UpdatedAt = time.GetUtcNow();
    }

    internal static CardioEntryDto ToDto(CardioEntry entry) =>
        new(entry.Id, entry.Date, entry.Type, entry.DurationMinutes, entry.DistanceMiles);
}
