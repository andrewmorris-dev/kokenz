using FluentValidation;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class SetParentPin : Kokenz.Web.Shared.Auth.Profiles.SetParentPin
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent/pin", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<SetParentPin>()
                .WithTags("Auth")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    internal sealed class Handler(
        IModuleDb db,
        ParentPinService pinService,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var householdId = RequireHouseholdId();
            var profileId = RequireProfileId();

            var parentProfile = await db.Profiles
                .SingleOrDefaultAsync(
                    profile => profile.Id == profileId
                               && profile.HouseholdId == householdId
                               && profile.Type == ProfileType.Parent,
                    cancellationToken);

            if (parentProfile is null)
            {
                throw new ParentProfileMissingException(userId);
            }

            if (!string.IsNullOrWhiteSpace(parentProfile.PinHash))
            {
                if (string.IsNullOrWhiteSpace(request.CurrentPin))
                {
                    throw new CurrentPinRequiredException();
                }

                var pinResult = await pinService.VerifyAsync(parentProfile, request.CurrentPin, cancellationToken);
                if (pinResult.Status == ParentPinVerificationStatus.LockedOut)
                {
                    throw new PinLockedException();
                }

                if (pinResult.Status != ParentPinVerificationStatus.Success)
                {
                    throw new InvalidCurrentPinException();
                }
            }

            await pinService.SetPinAsync(parentProfile, request.NewPin, cancellationToken);
            return new Response(parentProfile.Id);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }

        private Guid RequireProfileId()
        {
            if (Context.ProfileId is not { } profileId || profileId == Guid.Empty)
            {
                throw new InvalidOperationException("Active profile context is required.");
            }

            return profileId;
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

            RuleFor(request => request.NewPin)
                .NotEmpty()
                .Must(IsAllowedPin)
                .WithMessage("PIN must be 4 or 6 digits.");

            When(request => !string.IsNullOrWhiteSpace(request.CurrentPin), () =>
            {
                RuleFor(request => request.CurrentPin!)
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


