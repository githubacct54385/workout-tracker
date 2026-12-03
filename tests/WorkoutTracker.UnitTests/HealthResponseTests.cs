using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.UnitTests;

public class HealthResponseTests
{
    [Fact]
    public void Ok_ReturnsHealthyStatus()
    {
        var response = HealthResponse.Ok();

        Assert.Equal(HealthResponse.Healthy, response.Status);
    }
}
