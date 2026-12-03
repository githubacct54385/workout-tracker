using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<HealthResponse> Get() => Ok(HealthResponse.Ok());
}
