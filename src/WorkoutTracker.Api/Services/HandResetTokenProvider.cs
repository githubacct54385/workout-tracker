using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Settings for reset links an admin sends by hand. They last longer than emailed
/// ones, since the friend may not see the message for a while.
/// </summary>
public sealed class HandResetTokenOptions : DataProtectionTokenProviderOptions
{
    public const string ProviderName = "HandReset";

    public HandResetTokenOptions()
    {
        Name = ProviderName;
        TokenLifespan = TimeSpan.FromHours(24);
    }
}

public sealed class HandResetTokenProvider(
    IDataProtectionProvider protection,
    IOptions<HandResetTokenOptions> options,
    ILogger<DataProtectorTokenProvider<IdentityUser<Guid>>> logger)
    : DataProtectorTokenProvider<IdentityUser<Guid>>(protection, options, logger);
