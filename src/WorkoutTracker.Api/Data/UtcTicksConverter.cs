using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WorkoutTracker.Api.Data;

/// <summary>
/// Stores a <see cref="DateTimeOffset"/> as UTC ticks and reads it back with a
/// zero offset. All timestamps in the app are UTC.
/// </summary>
public sealed class UtcTicksConverter() : ValueConverter<DateTimeOffset, long>(
    value => value.UtcTicks,
    ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
