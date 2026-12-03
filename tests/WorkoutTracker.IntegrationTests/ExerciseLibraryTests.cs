using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.IntegrationTests;

/// <summary>The starter exercise library and the endpoint that lists it.</summary>
public class ExerciseLibraryTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task Migration_SeedsTheApprovedStarterExercises()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var seeded = await SeededExercisesAsync(db);

            Assert.InRange(seeded.Count, 35, 70);
            Assert.All(seeded, e => Assert.Equal(ExerciseStatus.Approved, e.Status));
            Assert.Equal(seeded.Count, seeded.Select(e => e.Name).Distinct().Count());

            // Fixed IDs: plans and later migrations can refer to them.
            var pushUp = Assert.Single(seeded, e => e.Name == "Push-up");
            Assert.Equal(Guid.Parse("5eed0000-0000-4000-8000-000000000001"), pushUp.Id);
        }
    }

    [Fact]
    public async Task EveryMuscleGroup_HasTwoExercisesIncludingABodyweightOne()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var strength = (await SeededExercisesAsync(db)).Where(e => e.Kind == ExerciseKind.Strength).ToList();

            Assert.All(Enum.GetValues<MuscleGroup>(), muscle =>
            {
                var forMuscle = strength.Where(e => e.MuscleGroup == muscle).ToList();
                Assert.True(forMuscle.Count >= 2, $"{muscle} has {forMuscle.Count} exercises");
                Assert.Contains(forMuscle, e => e.Equipment.Count == 0);
            });
        }
    }

    [Fact]
    public async Task EveryStrengthExercise_HasHelperMusclesOtherThanItsMainMuscle()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var strength = (await SeededExercisesAsync(db)).Where(e => e.Kind == ExerciseKind.Strength);

            Assert.All(strength, e =>
            {
                Assert.NotEmpty(e.HelperMuscles);
                Assert.DoesNotContain(e.HelperMuscles, h => h.MuscleGroup == e.MuscleGroup);
            });
        }
    }

    [Fact]
    public async Task Migration_SeedsRunningCyclingAndWalkingAsCardio()
    {
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            var cardio = (await SeededExercisesAsync(db))
                .Where(e => e.Kind == ExerciseKind.Cardio)
                .Select(e => e.Name)
                .Order();

            Assert.Equal(["Cycling", "Running", "Walking"], cardio);
        }
    }

    [Fact]
    public async Task DeletingAnExercise_DeletesItsHelperMuscles()
    {
        var exercise = new Exercise
        {
            Id = Guid.NewGuid(),
            Name = "Test press",
            MuscleGroup = MuscleGroup.Chest,
            HelperMuscles = [new ExerciseHelperMuscle { MuscleGroup = MuscleGroup.Triceps }],
        };
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync();

            await db.Exercises.Where(e => e.Id == exercise.Id).ExecuteDeleteAsync();

            Assert.False(await db.ExerciseHelperMuscles.AnyAsync(h => h.ExerciseId == exercise.Id));
        }
    }

    [Fact]
    public async Task SignedOut_CannotListExercises()
    {
        var client = factory.CreateBrowserClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/exercises")).StatusCode);
    }

    [Fact]
    public async Task SignedIn_ListsOnlyApprovedExercisesWithTheirMuscles()
    {
        var pendingId = Guid.NewGuid();
        var rejectedId = Guid.NewGuid();
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.Exercises.AddRange(
                new Exercise { Id = pendingId, Name = "Pending lift", Status = ExerciseStatus.Pending },
                new Exercise { Id = rejectedId, Name = "Rejected lift", Status = ExerciseStatus.Rejected });
            await db.SaveChangesAsync();
        }

        var client = factory.CreateBrowserClient();
        (await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"user-{Guid.NewGuid():N}@example.test", Password = "correct horse battery" }))
            .EnsureSuccessStatusCode();

        var exercises = await client.GetFromJsonAsync<List<ExerciseDto>>("/api/exercises");

        Assert.NotNull(exercises);
        Assert.DoesNotContain(exercises, e => e.Id == pendingId || e.Id == rejectedId);
        Assert.True(exercises.Count >= 35);

        var bench = Assert.Single(exercises, e => e.Name == "Barbell bench press");
        Assert.Equal(ExerciseKind.Strength, bench.Kind);
        Assert.Equal(MuscleGroup.Chest, bench.MuscleGroup);
        Assert.Equal([Equipment.Barbell, Equipment.Bench], bench.Equipment);
        Assert.Equal([MuscleGroup.Shoulders, MuscleGroup.Triceps], bench.HelperMuscles);

        // #41: every item an exercise needs, in a fixed order; none for bodyweight.
        Assert.Equal([Equipment.Barbell, Equipment.SquatRack], Assert.Single(exercises, e => e.Name == "Barbell back squat").Equipment);
        Assert.Equal([Equipment.Dumbbell, Equipment.Bench], Assert.Single(exercises, e => e.Name == "Incline dumbbell press").Equipment);
        Assert.Equal([Equipment.PullUpBar], Assert.Single(exercises, e => e.Name == "Pull-up").Equipment);
        Assert.Empty(Assert.Single(exercises, e => e.Name == "Push-up").Equipment);
        Assert.Empty(Assert.Single(exercises, e => e.Name == "Prone lat pulldown").Equipment);
    }

    [Fact]
    public async Task DeletingAnExercise_DeletesItsEquipment()
    {
        var exercise = new Exercise
        {
            Id = Guid.NewGuid(),
            Name = "Test bench row",
            MuscleGroup = MuscleGroup.UpperBack,
            Equipment = [new ExerciseEquipment { Equipment = Equipment.Dumbbell }, new ExerciseEquipment { Equipment = Equipment.Bench }],
        };
        var (scope, db) = factory.CreateDbContext();
        using (scope)
        {
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync();

            await db.Exercises.Where(e => e.Id == exercise.Id).ExecuteDeleteAsync();

            Assert.False(await db.ExerciseEquipment.AnyAsync(e => e.ExerciseId == exercise.Id));
        }
    }

    private static Task<List<Exercise>> SeededExercisesAsync(AppDbContext db) =>
        db.Exercises
            .AsNoTracking()
            .Include(e => e.HelperMuscles)
            .Include(e => e.Equipment)
            .Where(e => e.Status == ExerciseStatus.Approved)
            .ToListAsync();
}
