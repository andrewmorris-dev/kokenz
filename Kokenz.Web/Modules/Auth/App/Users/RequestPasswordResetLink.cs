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
/// Auth module use case for requesting a password reset link by email.
/// </summary>
/// <remarks>
/// Returns a generic response even when the email does not exist or is not confirmed to prevent account enumeration.
/// </remarks>
internal class RequestPasswordResetLink : Kokenz.Web.Shared.Auth.Users.RequestPasswordResetLink
{
    /// <summary>
    /// Generates a password reset token and enqueues an outbox email notification when applicable.
    /// </summary>
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        IModuleDb db,
        IOutboxQueue outbox,
        IHandlerContextAccessor contextAccessor)
        : IHandler<Request, Response>
    {
        /// <summary>
        /// Creates a password reset URL and enqueues a <c>PasswordResetLinkRequested</c> outbox event when the user exists and has a confirmed email.
        /// </summary>
        /// <param name="request">The request containing the email and base URL.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>An empty response regardless of whether a matching account exists.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var normalizedEmail = request.Email.Trim();
            var user = await userManager.FindByEmailAsync(normalizedEmail);
            if (user is null || !(await userManager.IsEmailConfirmedAsync(user)))
            {
                return new Response();
            }

            var code = await userManager.GeneratePasswordResetTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var baseUri = new Uri(request.BaseUrl.Trim(), UriKind.Absolute);
            var resetUri = new Uri(baseUri, "Account/ResetPassword").ToString();
            var callbackUrl = QueryHelpers.AddQueryString(resetUri, new Dictionary<string, string?>
            {
                ["code"] = code
            });

            var requestId = ResolveRequestId(contextAccessor.Current?.RequestId);
            var recipientEmail = user.Email ?? normalizedEmail;

            outbox.Enqueue(new PasswordResetLinkRequested(
                user.Id,
                recipientEmail,
                callbackUrl,
                DateTimeOffset.UtcNow,
                requestId), requestId.ToString("N"));

            await db.SaveChangesAsync(cancellationToken);
            return new Response();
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
            RuleFor(request => request.Email)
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
