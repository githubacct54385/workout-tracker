using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

public class DatabaseTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Startup_AppliesAllMigrationsToEmptyFile()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Contains("20261203065211_InitialCreate", await db.Database.GetAppliedMigrationsAsync());
        }
    }

    [Fact]
    public void Model_HasNoChangesMissingFromMigrations()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            Assert.False(db.Database.HasPendingModelChanges());
        }
    }

    [Fact]
    public async Task SessionWithSetLog_CanBeWrittenAndReadBack()
    {
        var userId = await factory.CreateUserAsync();
        var exercise = new Exercise
        {
            Id = Guid.NewGuid(),
            Name = "Goblet squat",
            Kind = ExerciseKind.Strength,
            MuscleGroup = MuscleGroup.Quads,
            Equipment = [new ExerciseEquipment { Equipment = Equipment.Dumbbell }],
            Status = ExerciseStatus.Approved,
        };
        var completedAt = new DateTimeOffset(2026, 12, 3, 7, 30, 15, TimeSpan.Zero);
        var session = new WorkoutSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Date = new DateOnly(2026, 12, 3),
            StartedAt = completedAt.AddMinutes(-5),
            SetLogs =
            [
                new SetLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    ExerciseId = exercise.Id,
                    SetNumber = 1,
                    Reps = 10,
                    WeightLb = 44.0925m,
                    WasAdjusted = true,
                    CompletedAt = completedAt,
                    UpdatedAt = completedAt,
                },
            ],
        };

        var (writeScope, writeDb) = factory.CreateDbContext();
        using (writeScope)
        {
            writeDb.Exercises.Add(exercise);
            writeDb.WorkoutSessions.Add(session);
            await writeDb.SaveChangesAsync();
        }

        var (readScope, readDb) = factory.CreateDbContext();
        using (readScope)
        {
            var saved = await readDb.WorkoutSessions
                .Include(s => s.SetLogs)
                .SingleAsync(s => s.Id == session.Id);

            Assert.Equal(new DateOnly(2026, 12, 3), saved.Date);
            var set = Assert.Single(saved.SetLogs);
            Assert.Equal(44.0925m, set.WeightLb);
            Assert.True(set.WasAdjusted);
            Assert.Equal(completedAt, set.CompletedAt);
            Assert.Equal(TimeSpan.Zero, set.CompletedAt.Offset);
            Assert.Null(set.DeletedAt);

            var savedExercise = await readDb.Exercises.SingleAsync(e => e.Id == exercise.Id);
            Assert.Equal(ExerciseStatus.Approved, savedExercise.Status);
        }
    }

    [Fact]
    public async Task Enums_AreStoredByName()
    {
        var id = await factory.CreateUserAsync();
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.UserSettings.Add(new UserSettings { UserId = id, WeightUnit = WeightUnit.Kg });
            await db.SaveChangesAsync();

            var stored = await db.Database
                .SqlQuery<string>($"SELECT WeightUnit AS Value FROM UserSettings WHERE UserId = {id}")
                .SingleAsync();

            Assert.Equal("Kg", stored);
        }
    }

    [Fact]
    public async Task Timestamps_CanBeFilteredAndSortedInQueries()
    {
        var userId = await factory.CreateUserAsync();
        var start = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.CardioEntries.AddRange(
                new CardioEntry { Id = Guid.NewGuid(), UserId = userId, Type = CardioType.Running, DurationMinutes = 30, UpdatedAt = start.AddHours(3) },
                new CardioEntry { Id = Guid.NewGuid(), UserId = userId, Type = CardioType.Walking, DurationMinutes = 20, UpdatedAt = start.AddHours(1) },
                new CardioEntry { Id = Guid.NewGuid(), UserId = userId, Type = CardioType.Cycling, DurationMinutes = 45, UpdatedAt = start.AddHours(-1) });
            await db.SaveChangesAsync();

            // "Changed since" query used by offline sync, evaluated in SQLite.
            var changed = await db.CardioEntries
                .Where(c => c.UserId == userId && c.UpdatedAt > start)
                .OrderBy(c => c.UpdatedAt)
                .Select(c => c.Type)
                .ToListAsync();

            Assert.Equal([CardioType.Walking, CardioType.Running], changed);
        }
    }

    [Fact]
    public async Task SecondSessionForSameUserAndDay_IsRejected()
    {
        var userId = await factory.CreateUserAsync();
        var date = new DateOnly(2026, 12, 4);
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.WorkoutSessions.Add(new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date });
            await db.SaveChangesAsync();

            db.WorkoutSessions.Add(new WorkoutSession { Id = Guid.NewGuid(), UserId = userId, Date = date });

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public void MissingConnectionString_StopsStartupWithClearError()
    {
        using var noDatabase = factory.WithWebHostBuilder(builder =>
            builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionStringName}", ""));

        var error = Assert.Throws<InvalidOperationException>(() => noDatabase.CreateClient());

        Assert.Contains("ConnectionStrings__Default", error.Message);
    }
}
