using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.UnitTests;

public class UserSettingsServiceTests
{
    private static readonly Guid SignedInUser = Guid.NewGuid();

    [Fact]
    public async Task Get_WithNoSavedSettings_ReturnsPoundsAndMiles()
    {
        var service = new UserSettingsService(new FakeRepository(), new FakeCurrentUser());

        var settings = await service.GetAsync(CancellationToken.None);

        Assert.Equal(new UserSettingsDto(WeightUnit.Lb, DistanceUnit.Miles), settings);
    }

    [Fact]
    public async Task Update_SavesForTheSignedInUser()
    {
        var repository = new FakeRepository();
        var service = new UserSettingsService(repository, new FakeCurrentUser());

        await service.UpdateAsync(new UserSettingsDto(WeightUnit.Kg, DistanceUnit.Km), CancellationToken.None);

        var saved = Assert.Single(repository.Saved);
        Assert.Equal(SignedInUser, saved.UserId);
        Assert.Equal(WeightUnit.Kg, saved.WeightUnit);
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public Guid Id => SignedInUser;
    }

    private sealed class FakeRepository : IUserSettingsRepository
    {
        public List<UserSettings> Saved { get; } = [];

        public Task<UserSettings?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Saved.SingleOrDefault(s => s.UserId == userId));

        public Task SaveAsync(Guid userId, WeightUnit weightUnit, DistanceUnit distanceUnit, CancellationToken cancellationToken)
        {
            Saved.Add(new UserSettings { UserId = userId, WeightUnit = weightUnit, DistanceUnit = distanceUnit });
            return Task.CompletedTask;
        }
    }
}
