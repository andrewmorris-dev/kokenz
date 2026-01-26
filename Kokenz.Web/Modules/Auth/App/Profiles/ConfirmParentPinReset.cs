using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class ConfirmParentPinReset : Kokenz.Web.Shared.Auth.Profiles.ConfirmParentPinReset
{
    internal enum Outcome
    {
        Success,
        InvalidToken
    }

    internal sealed record Result(Outcome Outcome, Response? Response = null);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent/pin/confirm",
                    async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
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

                        if (result.Outcome == Outcome.InvalidToken)
                        {
                            return Results.BadRequest(new { error = "Invalid reset token." });
                        }

                        return Results.Ok(result.Response);
                    })
                .WithModuleName<ConfirmParentPinReset>()
                .WithTags("Auth")
                .AllowAnonymous();
        }
    }

    internal sealed class Handler(
        UserManager<AppUser> userManager,
        IModuleDb db,
        ParentPinService pinService,
        IHandlerContextAccessor contextAccessor)
        : IHandler<Request, Result>
    {
        public async Task<Result> Execute(Request request, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null)
            {
                return new Result(Outcome.InvalidToken);
            }

            var isValid = await userManager.VerifyUserTokenAsync(
                user,
                TokenOptions.DefaultProvider,
                AuthTokenPurposes.ParentPinReset,
                request.Token);

            if (!isValid)
            {
                return new Result(Outcome.InvalidToken);
            }

            var parentProfile = await db.Profiles
                .SingleOrDefaultAsync(
                    profile => profile.UserId == user.Id && profile.Type == ProfileType.Parent,
                    cancellationToken);

            if (parentProfile is null)
            {
                return new Result(Outcome.InvalidToken);
            }

            await pinService.SetPinAsync(parentProfile, request.NewPin, cancellationToken);
            var requestId = ResolveRequestId(contextAccessor.Current?.RequestId);
            var email = user.Email ?? request.Email;
            parentProfile.CompleteParentPinReset(email, requestId);
            await db.SaveChangesAsync(cancellationToken);

            return new Result(Outcome.Success, new Response(parentProfile.Id));
        }

        private static Guid ResolveRequestId(string? requestId)
        {
            return Guid.TryParse(requestId, out var parsed)
                ? parsed
                : Guid.NewGuid();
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

            RuleFor(request => request.Email)
                .NotEmpty()
                .EmailAddress();

            RuleFor(request => request.Token)
                .NotEmpty();

            RuleFor(request => request.NewPin)
                .NotEmpty()
                .Must(IsAllowedPin)
                .WithMessage("PIN must be 4 or 6 digits.");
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
