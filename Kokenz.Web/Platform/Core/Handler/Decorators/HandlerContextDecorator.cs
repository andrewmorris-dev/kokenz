using System.Security.Claims;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Components.Authorization;

namespace Kokenz.Web.Platform.Core.Handler.Decorators;

/// <summary>
/// Provides a decorator for handler execution that establishes and manages the current HandlerContext for each request,
/// supporting HTTP, Blazor Server, and background scenarios.
/// </summary>
/// <remarks>This decorator ensures that a HandlerContext is available for each handler invocation, propagating
/// correlation and request identifiers as appropriate for the execution environment. It supports HTTP requests, Blazor
/// Server interactive sessions, and background processing, automatically selecting the appropriate context source. If
/// an existing HandlerContext is present, it is reused with a new request identifier. This class is typically used in
/// middleware or pipeline scenarios to provide consistent context information for logging, tracing, or auditing
/// purposes.</remarks>
/// <param name="handlerAccessor">The handlerAccessor used to get or set the current HandlerContext for the executing request. Cannot be null.</param>
/// <param name="httpAccessor">The HTTP context handlerAccessor used to extract request and user information when handling HTTP requests. May be null if
/// HTTP context is not available.</param>
/// <param name="auth">The authentication state provider used to obtain user information in Blazor Server scenarios. May be null if
/// authentication state is not required.</param>
public class HandlerContextDecorator(
    IHandlerContextAccessor handlerAccessor,
    IHttpContextAccessor? httpAccessor,
    IDeviceSessionTokenResolver tokenResolver,
    IActiveProfileContextResolver? activeProfileResolver = null,
    AuthenticationStateProvider? auth = null) : IHandlerDecorator
{
    public async Task<TResponse> Invoke<TRequest, TResponse>(Func<TRequest, CancellationToken, Task<TResponse>> next, TRequest request, CancellationToken cancellationToken)
    {
        // If a parent context exists, reuse correlation; mint a new request id
        if (handlerAccessor.Current is { } parent)
        {
            var child = parent with { RequestId = NewId() };

            return await InvokeWithContext(child, next, request, cancellationToken);
        }

        if (httpAccessor?.HttpContext is HttpContext httpContext)
        {
            var ctx = await EnrichWithActiveProfileAsync(FromHttp(httpContext), cancellationToken);
            var stored = TryStoreHandlerContext(httpContext, ctx);

            try
            {
                return await InvokeWithContext(ctx, next, request, cancellationToken);
            }
            finally
            {
                if (stored)
                {
                    httpContext.Items.Remove(HandlerContextItems.HttpContextKey);
                }
            }
        }

        if (auth is not null)
        {
            var state = await auth.GetAuthenticationStateAsync();
            var ctx = await EnrichWithActiveProfileAsync(ForInteractive(state.User), cancellationToken);

            return await InvokeWithContext(ctx, next, request, cancellationToken);
        }

        return await InvokeWithContext(ForBackground(), next, request, cancellationToken);
    }

    /// <summary>
    /// Establishes a scoped handler context and invokes the next delegate in the pipeline.
    /// </summary>
    /// <param name="context">The handler context to set for the duration of the invocation.</param>
    /// <param name="next">The next delegate to execute in the handler pipeline.</param>
    /// <param name="request">The request passed through the handler pipeline.</param>
    /// <param name="cancellationToken">Cancellation token for the handler invocation.</param>
    /// <returns>The response returned by the next delegate.</returns>
    private async Task<TResponse> InvokeWithContext<TRequest, TResponse>(
        HandlerContext context,
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        TRequest request,
        CancellationToken cancellationToken)
    {
        using var scope = handlerAccessor.Set(context);
        return await next(request, cancellationToken);
    }

    #region Helpers

    private async Task<HandlerContext> EnrichWithActiveProfileAsync(HandlerContext context, CancellationToken cancellationToken)
    {
        if (activeProfileResolver is null)
        {
            return context;
        }

        if (string.IsNullOrWhiteSpace(context.UserId) || !Guid.TryParse(context.UserId, out var userId))
        {
            return context;
        }

        var token = tokenResolver.ResolveToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return context;
        }

        var resolved = await activeProfileResolver.ResolveAsync(userId, token, cancellationToken);
        if (resolved is null)
        {
            return context;
        }

        return context with
        {
            HouseholdId = resolved.HouseholdId,
            ProfileId = resolved.ProfileId
        };
    }

    private static HandlerContext FromHttp(HttpContext httpContext)
    {
        httpContext.Request.Headers.TryGetValue("Idempotency-Key", out var idem);
        var userId = GetUserId(httpContext.User);

        string FirstNonEmpty(string a, string b) => !string.IsNullOrWhiteSpace(a) ? a : b;
        var corr = FirstNonEmpty(httpContext.Request.Headers["X-Correlation-Id"].ToString(), httpContext.TraceIdentifier);
        var req = FirstNonEmpty(httpContext.Request.Headers["X-Request-Id"].ToString(), httpContext.TraceIdentifier);

        return new HandlerContext(
            CorrelationId: string.IsNullOrWhiteSpace(corr) ? NewId() : corr,
            RequestId: string.IsNullOrWhiteSpace(req) ? NewId() : req,
            IdempotencyKey: string.IsNullOrWhiteSpace(idem) ? null : idem.ToString(),
            UserId: userId);
    }

    private static HandlerContext ForInteractive(ClaimsPrincipal? user) => new(
        UserId: GetUserId(user), RequestId: NewId(), CorrelationId: NewId(), IdempotencyKey: null);

    private static HandlerContext ForBackground(string? correlationId = null, string? userId = null) => new(
        UserId: userId, RequestId: NewId(), CorrelationId: correlationId ?? NewId(), IdempotencyKey: null);

    private static string? GetUserId(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true) return null;
        return user.FindFirst("sub")?.Value
               ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? user.Identity!.Name;
    }

    private static string NewId() => Guid.NewGuid().ToString("N");

    private static bool TryStoreHandlerContext(HttpContext httpContext, HandlerContext context)
    {
        if (httpContext.Items.ContainsKey(HandlerContextItems.HttpContextKey))
        {
            return false;
        }

        httpContext.Items[HandlerContextItems.HttpContextKey] = context;
        return true;
    }

    #endregion
}

