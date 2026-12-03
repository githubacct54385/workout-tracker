using System.Security.Claims;

namespace WorkoutTracker.Api.Services;

/// <summary>The user signed in on the current request.</summary>
public interface ICurrentUser
{
    /// <summary>The signed-in user's ID. Throws if nobody is signed in.</summary>
    Guid Id { get; }
}

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id)
                ? id
                : throw new InvalidOperationException("No user is signed in on this request.");
        }
    }
}
