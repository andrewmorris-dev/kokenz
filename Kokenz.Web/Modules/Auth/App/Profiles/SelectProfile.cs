using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for selecting an active profile for the current device session.
/// </summary>
/// <remarks>
/// Persists profile selection to a device session identified by a device session token (cookie or header, depending on client).
/// When selecting a parent profile, a PIN may be required and a parent-verified window is recorded for idle-lock behavior.
/// </remarks>
internal class SelectProfile : Kokenz.Web.Shared.Auth.Profiles.SelectProfile
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for selecting profiles.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/select</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/select", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<SelectProfile>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    /// <summary>
    /// Selects the requested profile and updates/creates the device session record.
    /// </summary>
    internal sealed class Handler(
        IModuleDb db,
        ParentPinService pinService,
        IDeviceSessionTokenResolver tokenResolver,
        IOptions<Kokenz.Web.Modules.Auth.Options.AuthOptions> options,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Selects a profile for the authenticated user and returns the device session token to persist the selection.
        /// </summary>
        /// <param name="request">The select request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The selected profile information and device session token.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the authenticated user id is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var profile = await db.Profiles
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.ProfileId, cancellationToken);

            if (profile is null)
            {
                throw new ProfileNotFoundException(request.ProfileId);
            }

            if (profile.InactivatedOn is not null || profile.DeletedOn is not null)
            {
                throw new ProfileInactiveException(request.ProfileId);
            }

            var hasAccess = await db.HouseholdMembers.AnyAsync(
                candidate => candidate.UserId == userId && candidate.HouseholdId == profile.HouseholdId,
                cancellationToken);

            if (!hasAccess)
            {
                throw new ProfileNotFoundException(request.ProfileId);
            }

            DateTimeOffset? parentVerifiedUntilUtc = null;
            if (profile.Type == ProfileType.Parent)
            {
                if (string.IsNullOrWhiteSpace(profile.PinHash))
                {
                    throw new ParentPinNotSetException(profile.Id);
                }

                if (string.IsNullOrWhiteSpace(request.Pin))
                {
                    throw new ParentPinRequiredException();
                }

                var pinResult = await pinService.VerifyAsync(profile, request.Pin, cancellationToken);
                if (pinResult.Status == ParentPinVerificationStatus.LockedOut)
                {
                    throw new PinLockedException();
                }

                if (pinResult.Status != ParentPinVerificationStatus.Success)
                {
                    throw new InvalidParentPinException();
                }

                var idleMinutes = options.Value.DeviceSession.ParentVerifiedIdleMinutes;
                parentVerifiedUntilUtc = idleMinutes > 0
                    ? DateTimeOffset.UtcNow.AddMinutes(idleMinutes)
                    : DateTimeOffset.UtcNow.AddMinutes(5);
            }

            var now = DateTimeOffset.UtcNow;
            var existingToken = tokenResolver.ResolveToken();

            DeviceSession? session = null;
            string token;

            if (!string.IsNullOrWhiteSpace(existingToken))
            {
                token = existingToken.Trim();
                var tokenHash = DeviceSessionTokens.HashToken(token);
                session = await db.DeviceSessions.SingleOrDefaultAsync(candidate =>
                        candidate.UserId == userId
                        && candidate.TokenHash == tokenHash
                        && candidate.RevokedOnUtc == null,
                    cancellationToken);
            }
            else
            {
                token = string.Empty;
            }

            if (session is null)
            {
                token = DeviceSessionTokens.CreateToken();
                var tokenHash = DeviceSessionTokens.HashToken(token);
                session = DeviceSession.Create(userId, tokenHash, now);
                db.DeviceSessions.Add(session);
            }

            session.SelectProfile(profile.Id, now, parentVerifiedUntilUtc);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(
                profile.Id,
                profile.Type.ToString().ToLowerInvariant(),
                token,
                parentVerifiedUntilUtc);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }
    }

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        private readonly int[] _allowedLengths;

        public Validator(Kokenz.Web.Modules.Auth.Options.AuthOptions.ParentPinOptions options)
        {
            _allowedLengths = options.AllowedLengths?.Length > 0
                ? options.AllowedLengths
                : [4, 6];

            RuleFor(request => request.ProfileId)
                .NotEmpty();

            When(request => !string.IsNullOrWhiteSpace(request.Pin), () =>
            {
                RuleFor(request => request.Pin!)
                    .Must(IsAllowedPin)
                    .WithMessage("PIN must be 4 or 6 digits.");
            });
        }

        private bool IsAllowedPin(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin))
            {
                return false;
            }

            return _allowedLengths.Contains(pin.Length) && pin.All(char.IsDigit);
        }
    }
}
