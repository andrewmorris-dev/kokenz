using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class ConfirmParentPinReset : Kokenz.Web.Shared.Auth.Profiles.ConfirmParentPinReset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent/pin/confirm",
                    async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                    {
                        var response = await handler.Execute<Request, Response>(request, cancellationToken);
                        return Results.Ok(response);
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
        : IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null)
            {
                throw new InvalidResetTokenException();
            }

            var isValid = await userManager.VerifyUserTokenAsync(
                user,
                TokenOptions.DefaultProvider,
                AuthTokenPurposes.ParentPinReset,
                request.Token);

            if (!isValid)
            {
                throw new InvalidResetTokenException();
            }

            var parentProfile = await db.Profiles
                .Join(
                    db.Households.Where(household => household.OwnerUserId == user.Id && household.DeletedOn == null),
                    profile => profile.HouseholdId,
                    household => household.Id,
                    (profile, _) => profile)
                .FirstOrDefaultAsync(profile => profile.Type == ProfileType.Parent, cancellationToken);

            if (parentProfile is null)
            {
                throw new InvalidResetTokenException();
            }

            await pinService.SetPinAsync(parentProfile, request.NewPin, cancellationToken);
            var requestId = ResolveRequestId(contextAccessor.Current?.RequestId);
            var email = user.Email ?? request.Email;
            parentProfile.CompleteParentPinReset(email, requestId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(parentProfile.Id);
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
