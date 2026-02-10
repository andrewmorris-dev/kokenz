using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Resolves the active profile selection for a user/device-session token pair.
/// </summary>
/// <remarks>
/// The resolved context is cached in <see cref="HttpContext.Items"/> for the lifetime of the request to avoid
/// repeating database lookups. The resolver also performs guard checks (session revoked/expired, profile inactive,
/// not a household member) and clears selection when invalid.
/// </remarks>
internal sealed class ActiveProfileContextResolver(
    IModuleDb db,
    IOptions<AuthOptions> options,
    IHttpContextAccessor httpContextAccessor) : IActiveProfileContextResolver
{
    private const string HttpContextCacheKey = "__kokenz_active_profile_context";
    private static readonly object NullSentinel = new();

    /// <summary>
    /// Resolves the active profile context for the given user and device session token.
    /// </summary>
    /// <param name="userId">The authenticated user id.</param>
    /// <param name="deviceSessionToken">The device session token presented by the client.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The active profile context, or <c>null</c> when no valid selection exists.</returns>
    public async Task<ActiveProfileContext?> ResolveAsync(
        Guid userId,
        string deviceSessionToken,
        CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext?.Items.TryGetValue(HttpContextCacheKey, out var cached) == true)
        {
            return ReferenceEquals(cached, NullSentinel) ? null : cached as ActiveProfileContext;
        }

        if (userId == Guid.Empty)
        {
            return Cache(httpContext, null);
        }

        if (string.IsNullOrWhiteSpace(deviceSessionToken))
        {
            return Cache(httpContext, null);
        }

        var tokenHash = DeviceSessionTokens.HashToken(deviceSessionToken);
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return Cache(httpContext, null);
        }

        var now = DateTimeOffset.UtcNow;

        var session = await db.DeviceSessions
            .SingleOrDefaultAsync(candidate =>
                candidate.UserId == userId
                && candidate.TokenHash == tokenHash
                && candidate.RevokedOnUtc == null,
                cancellationToken);

        // Treat device sessions as inactive/expired after a long period of no activity.
        // This is important for header-based transports (MAUI) where the token might otherwise live forever.
        var ttlDays = options.Value.DeviceSession.CookieDays;
        if (ttlDays > 0 && session is not null)
        {
            var cutoff = now.AddDays(-ttlDays);
            if (session.LastSeenUtc < cutoff)
            {
                session.ClearSelection(now);
                session.Revoke(now);
                await db.SaveChangesAsync(cancellationToken);
                return Cache(httpContext, null);
            }
        }

        if (session?.ActiveProfileId is not { } activeProfileId)
        {
            return Cache(httpContext, null);
        }

        var profile = await db.Profiles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == activeProfileId, cancellationToken);

        if (profile is null || profile.DeletedOn is not null || profile.InactivatedOn is not null)
        {
            session.ClearSelection(now);
            await db.SaveChangesAsync(cancellationToken);
            return Cache(httpContext, null);
        }

        var isMember = await db.HouseholdMembers.AnyAsync(
            candidate => candidate.UserId == userId && candidate.HouseholdId == profile.HouseholdId,
            cancellationToken);

        if (!isMember)
        {
            session.ClearSelection(now);
            await db.SaveChangesAsync(cancellationToken);
            return Cache(httpContext, null);
        }

        var isParent = profile.Type == ProfileType.Parent;
        var requiresPin = profile.RequiresPin;
        var verifiedUntil = session.ParentVerifiedUntilUtc;

        var changed = false;

        if (isParent && !requiresPin && verifiedUntil is not null)
        {
            session.ClearParentVerification(now);
            verifiedUntil = null;
            changed = true;
        }
        else if (isParent && requiresPin && verifiedUntil is { } until && until > now)
        {
            var idleMinutes = options.Value.DeviceSession.ParentVerifiedIdleMinutes;
            if (idleMinutes > 0)
            {
                var extended = now.AddMinutes(idleMinutes);
                if (extended > until)
                {
                    session.SelectProfile(profile.Id, now, extended);
                    verifiedUntil = extended;
                    changed = true;
                }
            }
        }

        if (!changed)
        {
            session.Touch(now);
            changed = true;
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return Cache(httpContext, new ActiveProfileContext(
            profile.HouseholdId,
            profile.Id,
            isParent,
            requiresPin,
            verifiedUntil));
    }

    private static ActiveProfileContext? Cache(HttpContext? httpContext, ActiveProfileContext? resolved)
    {
        if (httpContext is not null)
        {
            httpContext.Items[HttpContextCacheKey] = resolved ?? NullSentinel;
        }

        return resolved;
    }
}
