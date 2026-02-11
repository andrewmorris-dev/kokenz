using Kokenz.Shared.Results;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.Infrastructure;

/// <summary>
/// Ensures Gateway endpoints (<c>/api/gateway/*</c>) always return a Result envelope, even for
/// authorization failures (401/403). This keeps client-side gateway callers from having to
/// special-case empty bodies for auth failures.
/// </summary>
internal sealed class GatewayAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private static readonly AuthorizationMiddlewareResultHandler DefaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Succeeded)
        {
            await next(context);
            return;
        }

        if (!context.Request.Path.StartsWithSegments("/api/gateway", StringComparison.OrdinalIgnoreCase))
        {
            await DefaultHandler.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var statusCode = authorizeResult.Challenged
            ? StatusCodes.Status401Unauthorized
            : StatusCodes.Status403Forbidden;

        var problem = CreateGatewayProblem(context, statusCode, authorizeResult);
        var payload = Result<object?>.Failure(problem);

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(payload);
    }

    private static ResultProblem CreateGatewayProblem(
        HttpContext context,
        int statusCode,
        PolicyAuthorizationResult authorizeResult)
    {
        if (statusCode == StatusCodes.Status401Unauthorized)
        {
            return new ResultProblem(
                "Unauthorized.",
                "Sign in to continue.",
                StatusCodes.Status401Unauthorized,
                Code: "unauthorized",
                TraceId: context.TraceIdentifier);
        }

        if (authorizeResult.AuthorizationFailure is { } failure)
        {
            var profileRequirement = failure.FailedRequirements
                .OfType<ProfileRequirement>()
                .FirstOrDefault();

            if (profileRequirement is not null)
            {
                if (profileRequirement.RequiredType is ProfileType.Parent)
                {
                    return new ResultProblem(
                        "Parent profile required.",
                        "Select a parent profile and enter your PIN to continue.",
                        StatusCodes.Status403Forbidden,
                        Code: "parent_profile_required",
                        TraceId: context.TraceIdentifier);
                }

                if (profileRequirement.RequiredType is ProfileType.Child)
                {
                    return new ResultProblem(
                        "Child profile required.",
                        "Select a child profile to continue.",
                        StatusCodes.Status403Forbidden,
                        Code: "child_profile_required",
                        TraceId: context.TraceIdentifier);
                }

                return new ResultProblem(
                    "Profile required.",
                    "Select a profile to continue.",
                    StatusCodes.Status403Forbidden,
                    Code: "profile_required",
                    TraceId: context.TraceIdentifier);
            }

            var failedActiveAccount = failure.FailedRequirements
                .OfType<ActiveAccountRequirement>()
                .Any();

            if (failedActiveAccount)
            {
                return new ResultProblem(
                    "Active account required.",
                    "This action requires an active account.",
                    StatusCodes.Status403Forbidden,
                    Code: "active_account_required",
                    TraceId: context.TraceIdentifier);
            }
        }

        var authorizeData = context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>();
        var requiresParentProfile = authorizeData?.Any(data =>
                string.Equals(data.Policy, IdentityPolicyNames.ParentProfile, StringComparison.Ordinal))
            ?? false;

        if (requiresParentProfile)
        {
            return new ResultProblem(
                "Parent profile required.",
                "Select a parent profile and enter your PIN to continue.",
                StatusCodes.Status403Forbidden,
                Code: "parent_profile_required",
                TraceId: context.TraceIdentifier);
        }

        var requiresChildProfile = authorizeData?.Any(data =>
                string.Equals(data.Policy, IdentityPolicyNames.ChildProfile, StringComparison.Ordinal))
            ?? false;

        if (requiresChildProfile)
        {
            return new ResultProblem(
                "Child profile required.",
                "Select a child profile to continue.",
                StatusCodes.Status403Forbidden,
                Code: "child_profile_required",
                TraceId: context.TraceIdentifier);
        }

        var requiresProfile = authorizeData?.Any(data =>
                string.Equals(data.Policy, IdentityPolicyNames.Profile, StringComparison.Ordinal))
            ?? false;

        if (requiresProfile)
        {
            return new ResultProblem(
                "Profile required.",
                "Select a profile to continue.",
                StatusCodes.Status403Forbidden,
                Code: "profile_required",
                TraceId: context.TraceIdentifier);
        }

        var requiresActiveAccount = authorizeData?.Any(data =>
                string.Equals(data.Policy, IdentityPolicyNames.ActiveAccount, StringComparison.Ordinal))
            ?? false;

        if (requiresActiveAccount)
        {
            return new ResultProblem(
                "Active account required.",
                "This action requires an active account.",
                StatusCodes.Status403Forbidden,
                Code: "active_account_required",
                TraceId: context.TraceIdentifier);
        }

        return new ResultProblem(
            "Forbidden.",
            null,
            StatusCodes.Status403Forbidden,
            Code: "forbidden",
            TraceId: context.TraceIdentifier);
    }
}

