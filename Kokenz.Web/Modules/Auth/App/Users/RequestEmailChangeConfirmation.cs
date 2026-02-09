using System.Text;
using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Kokenz.Web.Modules.Auth.App.Users;

/// <summary>
/// Auth module use case for requesting an email change confirmation link for the authenticated user.
/// </summary>
internal class RequestEmailChangeConfirmation : Kokenz.Web.Shared.Auth.Users.RequestEmailChangeConfirmation
{
    /// <summary>
    /// Generates a confirmation token and enqueues an outbox email notification.
    /// </summary>
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        IModuleDb db,
        IOutboxQueue outbox,
        IHandlerContextAccessor contextAccessor)
        : HandlerBase(contextAccessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates an email change confirmation URL and enqueues an <c>EmailConfirmationRequested</c> outbox event.
        /// </summary>
        /// <param name="request">The request containing the new email and base URL.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>An empty response.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                throw new InvalidOperationException("Authenticated user not found.");
            }

            var newEmail = request.NewEmail.Trim();
            var code = await userManager.GenerateChangeEmailTokenAsync(user, newEmail);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var baseUri = new Uri(request.BaseUrl.Trim(), UriKind.Absolute);
            var confirmUri = new Uri(baseUri, "Account/ConfirmEmailChange").ToString();
            var callbackUrl = QueryHelpers.AddQueryString(confirmUri, new Dictionary<string, string?>
            {
                ["userId"] = userId.ToString("D"),
                ["email"] = newEmail,
                ["code"] = code
            });

            var requestId = ResolveRequestId(Context.RequestId);

            outbox.Enqueue(new EmailConfirmationRequested(
                user.Id,
                newEmail,
                callbackUrl,
                DateTimeOffset.UtcNow,
                requestId), requestId.ToString("N"));

            await db.SaveChangesAsync(cancellationToken);
            return new Response();
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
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
        public Validator()
        {
            RuleFor(request => request.NewEmail)
                .NotEmpty()
                .EmailAddress();

            RuleFor(request => request.BaseUrl)
                .NotEmpty()
                .Must(BeAbsoluteUrl)
                .WithMessage("Base URL must be an absolute URL.");
        }

        private static bool BeAbsoluteUrl(string baseUrl)
            => !string.IsNullOrWhiteSpace(baseUrl)
               && Uri.TryCreate(baseUrl, UriKind.Absolute, out _);
    }
}
