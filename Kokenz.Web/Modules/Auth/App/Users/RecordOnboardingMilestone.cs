using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Auth.Users;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Users;

/// <summary>
/// Auth module use case for recording user onboarding milestones.
/// </summary>
internal class RecordOnboardingMilestone : Kokenz.Web.Shared.Auth.Users.RecordOnboardingMilestone
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for recording onboarding milestones.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/users/onboarding/milestones</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/users/onboarding/milestones", async (
                    HandlerInvoker handler,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<RecordOnboardingMilestone>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    /// <summary>
    /// Records a milestone as a generic attribute and publishes corresponding outbox events.
    /// </summary>
    internal sealed class Handler(
        IModuleDb db,
        UserManager<AppUser> userManager,
        IOutboxQueue outbox,
        IHandlerContextAccessor accessor,
        ILogger<RecordOnboardingMilestone> logger)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Records the supplied milestone for the authenticated user when it has not already been recorded.
        /// </summary>
        /// <remarks>
        /// On success, enqueues a <c>UserOnboardingMilestoneReached</c> outbox event. For certain milestones (for example
        /// <c>welcome</c>), additional events may be enqueued (for example welcome email request).
        /// </remarks>
        /// <param name="request">The milestone request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The normalized milestone and whether it was newly recorded.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the authenticated user id is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                throw new UserNotFoundException(userId);
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                throw new EmailRequiredException(userId);
            }

            var milestone = Normalize(request.Milestone);
            var key = UserOnboardingMilestones.AttributeKey(milestone);

            var alreadyRecorded = await db.GenericAttributes
                .Where(attribute =>
                    attribute.EntityId == userId &&
                    attribute.KeyGroup == UserOnboardingMilestones.AttributeGroup &&
                    attribute.Key == key)
                .AnyAsync(cancellationToken);

            if (alreadyRecorded)
            {
                return new Response(milestone, false);
            }

            db.GenericAttributes.Add(new GenericAttribute
            {
                EntityId = userId,
                KeyGroup = UserOnboardingMilestones.AttributeGroup,
                Key = key,
                Type = typeof(DateTimeOffset).FullName ?? "System.DateTimeOffset",
                Value = DateTimeOffset.UtcNow.ToString("O")
            });

            outbox.Enqueue(new UserOnboardingMilestoneReached(
                user.Id,
                user.Email,
                milestone,
                DateTimeOffset.UtcNow));

            if (string.Equals(milestone, UserOnboardingMilestones.WelcomeEligible, StringComparison.OrdinalIgnoreCase))
            {
                var requestId = ResolveRequestId(Context.RequestId);
                outbox.Enqueue(new WelcomeEmailRequested(
                    user.Id,
                    user.Email,
                    milestone,
                    DateTimeOffset.UtcNow,
                    requestId), requestId.ToString("N"));
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(ex, "Onboarding milestone {Milestone} already recorded for user {UserId}.", milestone, userId);
                }
                return new Response(milestone, false);
            }

            return new Response(milestone, true);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private static string Normalize(string milestone)
            => milestone.Trim().ToLowerInvariant();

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
            RuleFor(request => request.Milestone)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(200);
        }
    }
}
