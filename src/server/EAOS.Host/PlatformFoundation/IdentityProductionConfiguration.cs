using Microsoft.Extensions.Configuration;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Lockout applies only when both values are present and valid.
/// Missing values leave lockout disabled. A partial pair fails closed.
/// Thresholds are not invented by the host.
/// </summary>
internal sealed class IdentityLockoutOptions
{
    public static IdentityLockoutOptions Disabled { get; } = new(0, TimeSpan.Zero);

    public int FailedAttemptLimit { get; }

    public TimeSpan Duration { get; }

    public bool IsConfigured => FailedAttemptLimit > 0 && Duration > TimeSpan.Zero;

    public IdentityLockoutOptions(int failedAttemptLimit, TimeSpan duration)
    {
        FailedAttemptLimit = failedAttemptLimit;
        Duration = duration;
    }

    public static IdentityLockoutOptions From(IConfiguration configuration)
    {
        var limitText = configuration["IdentityLockout:FailedAttemptLimit"];
        var durationText = configuration["IdentityLockout:DurationMinutes"];
        var hasLimit = !string.IsNullOrWhiteSpace(limitText);
        var hasDuration = !string.IsNullOrWhiteSpace(durationText);
        if (!hasLimit && !hasDuration)
            return Disabled;
        if (!hasLimit || !hasDuration || !int.TryParse(limitText, out var limit) || !int.TryParse(durationText, out var duration) || limit < 1 || duration < 1)
            throw new InvalidOperationException("IdentityLockout requires FailedAttemptLimit and DurationMinutes as positive whole numbers, or both must be omitted.");
        return new IdentityLockoutOptions(limit, TimeSpan.FromMinutes(duration));
    }
}

internal readonly record struct IdentityLockoutState(int Failures, DateTimeOffset? LockoutEnd);

/// <summary>
/// Production refuses to start without access and refresh lifetimes.
/// Signing keys, email, SMS, recovery, and OTP provider names are not used by the current token and delivery design.
/// Naming one without a registered implementation stops the host instead of pretending the provider is active.
/// Development starts without these values. Password recovery stays non-enumerating and unsent until a delivery implementation is registered.
/// </summary>
internal static class IdentityProductionConfiguration
{
    public static readonly string[] UnimplementedProviders =
    [
        "IdentityTokens:SigningKey",
        "IdentityDelivery:EmailProvider",
        "IdentityDelivery:SmsProvider",
        "IdentityDelivery:RecoveryProvider",
        "IdentityOtp:Provider"
    ];

    public static void Require(bool development, IConfiguration configuration)
    {
        if (development)
            return;

        var tokens = IdentityTokenOptions.From(configuration);
        if (tokens.AccessLifetime is null || tokens.RefreshLifetime is null)
            throw new InvalidOperationException("Production requires IdentityTokens:AccessMinutes and IdentityTokens:RefreshMinutes as positive whole numbers.");
        if (tokens.RecoveryLifetime is null && !string.IsNullOrWhiteSpace(configuration["IdentityTokens:RecoveryMinutes"]))
            throw new InvalidOperationException("IdentityTokens:RecoveryMinutes must be a positive whole number when it is set.");

        IdentityLockoutOptions.From(configuration);
        foreach (var key in UnimplementedProviders)
        {
            if (!string.IsNullOrWhiteSpace(configuration[key]))
                throw new InvalidOperationException($"{key} is set, but no provider implementation is registered. Remove it until an approved provider is configured outside source control.");
        }
    }
}
