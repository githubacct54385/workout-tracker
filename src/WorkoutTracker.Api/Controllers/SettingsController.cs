using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public sealed class SettingsController(UserSettingsService settings) : ControllerBase
{
    [HttpGet]
    public Task<UserSettingsDto> Get(CancellationToken cancellationToken) =>
        settings.GetAsync(cancellationToken);

    [HttpPut]
    public Task<UserSettingsDto> Put(UserSettingsDto update, CancellationToken cancellationToken) =>
        settings.UpdateAsync(update, cancellationToken);
}
