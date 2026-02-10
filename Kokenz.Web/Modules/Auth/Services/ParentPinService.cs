using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Outcome of verifying a parent PIN for a parent profile.
/// </summary>
public enum ParentPinVerificationStatus
{
    /// <summary>
    /// PIN verification succeeded.
    /// </summary>
    Success,
    /// <summary>
    /// The parent profile has not set a PIN yet.
    /// </summary>
    NotSet,
    /// <summary>
    /// Verification is locked out due to too many failed attempts.
    /// </summary>
    LockedOut,
    /// <summary>
    /// The provided PIN is invalid.
    /// </summary>
    Invalid
}

/// <summary>
/// Result of a parent PIN verification attempt.
/// </summary>
/// <param name="Status">The verification status.</param>
/// <param name="LockedUntil">When the lockout ends (UTC) when <see cref="ParentPinVerificationStatus.LockedOut"/>.</param>
public sealed record ParentPinVerificationResult(
    ParentPinVerificationStatus Status,
    DateTimeOffset? LockedUntil = null);

/// <summary>
/// Verifies and sets parent profile PINs, including lockout behavior and audit logging.
/// </summary>
public sealed class ParentPinService(
    AuthOptions.ParentPinOptions options,
    IPasswordHasher<Profile> hasher,
    Data.IModuleDb db,
    ILogger<ParentPinService> logger,
    IHandlerContextAccessor contextAccessor)
{
    /// <summary>
    /// Verifies the provided PIN against the stored hash, applying lockout rules on failure.
    /// </summary>
    public async Task<ParentPinVerificationResult> VerifyAsync(Profile profile, string pin, CancellationToken cancellationToken)
    {
        EnsureParentProfile(profile);
        EnsureValidPin(pin);

        if (string.IsNullOrWhiteSpace(profile.PinHash))
        {
            return new ParentPinVerificationResult(ParentPinVerificationStatus.NotSet);
        }

        var now = DateTimeOffset.UtcNow;
        if (profile.PinLockoutEnd is { } lockoutEnd && lockoutEnd > now)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                using var scope = BeginPinScope(profile);
                logger.LogWarning("Parent PIN verification locked out until {LockedUntil}.", lockoutEnd);
            }
            return new ParentPinVerificationResult(ParentPinVerificationStatus.LockedOut, lockoutEnd);
        }

        var result = hasher.VerifyHashedPassword(profile, profile.PinHash, pin);
        if (result == PasswordVerificationResult.Success)
        {
            profile.ResetPinFailures();
            await db.SaveChangesAsync(cancellationToken);
            return new ParentPinVerificationResult(ParentPinVerificationStatus.Success);
        }

        profile.RecordPinFailure(now, options.MaxFailedAttempts, TimeSpan.FromMinutes(options.LockoutMinutes));
        await db.SaveChangesAsync(cancellationToken);

        if (profile.PinLockoutEnd is { } lockedUntil && lockedUntil > now)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                using var scope = BeginPinScope(profile);
                logger.LogWarning("Parent PIN locked out until {LockedUntil}.", lockedUntil);
            }
            return new ParentPinVerificationResult(ParentPinVerificationStatus.LockedOut, lockedUntil);
        }

        if (logger.IsEnabled(LogLevel.Warning))
        {
            using var scope = BeginPinScope(profile);
            logger.LogWarning(
                "Parent PIN verification failed. Attempt {Attempt}/{MaxAttempts}.",
                profile.PinFailedCount,
                options.MaxFailedAttempts);
        }

        return new ParentPinVerificationResult(ParentPinVerificationStatus.Invalid);
    }

    /// <summary>
    /// Sets (or replaces) the stored PIN hash for the profile and records the change timestamp.
    /// </summary>
    public async Task SetPinAsync(Profile profile, string pin, CancellationToken cancellationToken)
    {
        EnsureParentProfile(profile);
        EnsureValidPin(pin);

        var hash = hasher.HashPassword(profile, pin);
        profile.SetPinHash(hash, DateTimeOffset.UtcNow);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureParentProfile(Profile profile)
    {
        if (profile.Type != ProfileType.Parent)
        {
            throw new InvalidOperationException("PIN operations are only valid for parent profiles.");
        }
    }

    private void EnsureValidPin(string pin)
    {
        if (string.IsNullOrWhiteSpace(pin))
        {
            throw new ArgumentException("PIN is required.", nameof(pin));
        }

        var allowed = options.AllowedLengths.Length > 0
            ? options.AllowedLengths
            : [4, 6];

        if (!allowed.Contains(pin.Length) || !pin.All(char.IsDigit))
        {
            throw new ArgumentException("PIN must be 4 or 6 digits.", nameof(pin));
        }
    }

    private IDisposable? BeginPinScope(Profile profile)
    {
        var context = contextAccessor.Current;
        return logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = context?.CorrelationId,
            ["RequestId"] = context?.RequestId,
            ["UserId"] = context?.UserId,
            ["HouseholdId"] = profile.HouseholdId.ToString("N"),
            ["ProfileId"] = profile.Id.ToString("N"),
            ["ProfileType"] = profile.Type.ToString().ToLowerInvariant()
        });
    }
}
