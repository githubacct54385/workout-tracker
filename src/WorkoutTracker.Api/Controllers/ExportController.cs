using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/export")]
public sealed class ExportController(ExportService export) : ControllerBase
{
    private static readonly JsonSerializerOptions Readable = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>The signed-in user's data as a file to download.</summary>
    [HttpGet]
    public async Task<FileContentResult> Download(CancellationToken cancellationToken)
    {
        var data = await export.BuildAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return File(JsonSerializer.SerializeToUtf8Bytes(data, Readable), "application/json", "workout-data.json");
    }
}
