using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class SelectProfile : Kokenz.Web.Shared.Auth.Profiles.SelectProfile
{
    internal enum Outcome
    {
        Success,
        NotFound,
        Inactive,
        PinNotSet,
        PinRequired,
        LockedOut,
        InvalidPin
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/select", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    Result result;
                    try
                    {
                        result = await handler.Execute<Request, Result>(request, cancellationToken);
                    }
                    catch (ArgumentException ex)
                    {
                        return Results.BadRequest(new { error = ex.Message });
                    }

                    return result.Outcome switch
                    {
                        Outcome.NotFound => Results.NotFound(),
                        Outcome.Inactive => Results.Conflict(new { error = "Profile is inactive." }),
                        Outcome.PinNotSet => Results.Conflict(new { error = "Parent profile PIN is not set." }),
                        Outcome.PinRequired => Results.BadRequest(new { error = "PIN is required for parent profiles." }),
                        Outcome.LockedOut => Results.StatusCode(StatusCodes.Status423Locked),
                        Outcome.InvalidPin => Results.Forbid(),
                        _ => Results.Ok(result.Response!)
                    };
                })
                .WithModuleName<SelectProfile>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    internal sealed class Handler(
        IModuleDb db,
        UserManager<AppUser> userManager,
        ParentPinService pinService,
        SignInManager<AppUser> signInManager,
        IHttpContextAccessor httpContextAccessor,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var currentUser = await RequireUserAsync(userId);
            var profile = await db.Profiles
                .SingleOrDefaultAsync(candidate => candidate.UserId == userId && candidate.Id == request.ProfileId, cancellationToken);

            if (profile is null)
            {
                return new Result(Outcome.NotFound);
            }

            if (profile.InactivatedOn is not null || profile.DeletedOn is not null)
            {
                return new Result(Outcome.Inactive);
            }

            if (profile.Type == ProfileType.Parent)
            {
                if (string.IsNullOrWhiteSpace(profile.PinHash))
                {
                    return new Result(Outcome.PinNotSet);
                }

                if (string.IsNullOrWhiteSpace(request.Pin))
                {
                    return new Result(Outcome.PinRequired);
                }

                var pinResult = await pinService.VerifyAsync(profile, request.Pin, cancellationToken);
                if (pinResult.Status == ParentPinVerificationStatus.LockedOut)
                {
                    return new Result(Outcome.LockedOut);
                }

                if (pinResult.Status != ParentPinVerificationStatus.Success)
                {
                    return new Result(Outcome.InvalidPin);
                }
            }

            var httpContext = httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException("HTTP context is not available for profile sign-in.");

            var authResult = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            var isPersistent = authResult.Properties?.IsPersistent ?? false;

            var claims = new[]
            {
                new Claim(AuthClaimTypes.ProfileId, profile.Id.ToString("N")),
                new Claim(AuthClaimTypes.ProfileType, profile.Type.ToString().ToLowerInvariant())
            };

            await signInManager.SignInWithClaimsAsync(currentUser, isPersistent, claims);

            var response = new Response(profile.Id, profile.Type.ToString().ToLowerInvariant());
            return new Result(Outcome.Success, response);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private async Task<AppUser> RequireUserAsync(Guid userId)
        {
            var currentUser = await userManager.FindByIdAsync(userId.ToString());
            if (currentUser is null)
            {
                throw new InvalidOperationException("Authenticated user could not be resolved.");
            }

            return currentUser;
        }
    }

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
