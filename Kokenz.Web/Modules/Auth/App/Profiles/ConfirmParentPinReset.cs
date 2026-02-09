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

/// <summary>
/// Auth module use case for confirming a parent PIN reset and setting a new PIN.
/// </summary>
internal class ConfirmParentPinReset : Kokenz.Web.Shared.Auth.Profiles.ConfirmParentPinReset
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for confirming a parent PIN reset.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/parent/pin/confirm</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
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

    /// <summary>
    /// Verifies the reset token and updates the parent profile PIN.
    /// </summary>
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        IModuleDb db,
        ParentPinService pinService,
        IHandlerContextAccessor contextAccessor)
        : IHandler<Request, Response>
    {
        /// <summary>
        /// Confirms the reset token and sets the supplied PIN for the parent's profile.
        /// </summary>
        /// <param name="request">The confirm request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The updated parent profile id.</returns>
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
