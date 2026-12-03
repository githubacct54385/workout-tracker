using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Api.Data.Seed;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>
/// #41: the migration that turns each exercise's single equipment column into
/// a list. It runs on a database that was at the migration before it, with an
/// exercise added that is not in the seed list, like a user submission.
/// </summary>
public sealed class ExerciseEquipmentMigrationTests : IDisposable
{
    private const string MigrationBefore = "20261203174504_AddBodyweightPushPullExercises";

    private static readonly Guid KettlebellId = Guid.NewGuid();
    private static readonly Guid BodyweightId = Guid.NewGuid();

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"workouttracker-migration-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Migration_KeepsEveryExistingItem_AndAddsTheNewOnes()
    {
        await using (var before = CreateContext())
        {
            await before.GetService<IMigrator>().MigrateAsync(MigrationBefore);
            await before.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO Exercises (Id, Name, Description, Kind, MuscleGroup, Equipment, Status)
                VALUES ({KettlebellId}, 'Kettlebell halo', '', 'Strength', 'Shoulders', 'Kettlebell', 'Pending'),
                       ({BodyweightId}, 'Wall sit', '', 'Strength', 'Quads', 'None', 'Pending')
                """);
        }

        await using var db = CreateContext();
        await db.Database.MigrateAsync();

        var equipment = (await db.ExerciseEquipment.AsNoTracking().ToListAsync())
            .GroupBy(e => e.ExerciseId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Equipment).Order().ToList());

        // Not in the seed list: the single item is kept, and "None" becomes no items.
        Assert.Equal([Equipment.Kettlebell], equipment[KettlebellId]);
        Assert.False(equipment.ContainsKey(BodyweightId));
        Assert.True(await db.Exercises.AnyAsync(e => e.Id == BodyweightId));

        // Every seeded exercise, old and new, has exactly the items the seed list gives it.
        foreach (var exercise in ExerciseSeed.Library)
        {
            var expected = exercise.Equipment.Select(e => e.Equipment).Order().ToList();
            Assert.True(
                expected.SequenceEqual(equipment.GetValueOrDefault(exercise.Id) ?? []),
                $"{exercise.Name}: expected {EquipmentNeeds.Label(expected)}, got {EquipmentNeeds.Label(equipment.GetValueOrDefault(exercise.Id) ?? [])}.");
        }

        Assert.Equal(ExerciseSeed.Library.Count + 2, await db.Exercises.CountAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            File.Delete(_databasePath + suffix);
        }
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_databasePath}").Options);
}
