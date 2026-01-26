using System.Text;
using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Kokenz.Web.Modules.Auth.App.Users;

internal class RequestPasswordResetLink : Kokenz.Web.Shared.Auth.Users.RequestPasswordResetLink
{
    internal sealed class Handler(
        UserManager<AppUser> userManager,
        IModuleDb db,
        IOutboxQueue outbox,
        IHandlerContextAccessor contextAccessor)
        : IHandler<Request, Response>
    {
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
