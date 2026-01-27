using FluentValidation;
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
    internal enum Outcome
    {
        Success,
        ParentProfileMissing,
        CurrentPinRequired,
        LockedOut,
        InvalidCurrentPin
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent/pin", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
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
                        Outcome.ParentProfileMissing => Results.NotFound(),
                        Outcome.CurrentPinRequired => Results.BadRequest(new { error = "Current PIN is required." }),
                        Outcome.LockedOut => Results.StatusCode(StatusCodes.Status423Locked),
                        Outcome.InvalidCurrentPin => Results.Forbid(),
                        _ => Results.Ok(result.Response)
                    };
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
        : HandlerBase(accessor), IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var parentProfile = await db.Profiles
                .SingleOrDefaultAsync(
                    profile => profile.UserId == userId && profile.Type == ProfileType.Parent,
                    cancellationToken);

            if (parentProfile is null)
            {
                return new Result(Outcome.ParentProfileMissing);
            }

            if (!string.IsNullOrWhiteSpace(parentProfile.PinHash))
            {
                if (string.IsNullOrWhiteSpace(request.CurrentPin))
                {
                    return new Result(Outcome.CurrentPinRequired);
                }

                var pinResult = await pinService.VerifyAsync(parentProfile, request.CurrentPin, cancellationToken);
                if (pinResult.Status == ParentPinVerificationStatus.LockedOut)
                {
                    return new Result(Outcome.LockedOut);
                }

                if (pinResult.Status != ParentPinVerificationStatus.Success)
                {
                    return new Result(Outcome.InvalidCurrentPin);
                }
            }

            await pinService.SetPinAsync(parentProfile, request.NewPin, cancellationToken);
            return new Result(Outcome.Success, new Response(parentProfile.Id));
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


