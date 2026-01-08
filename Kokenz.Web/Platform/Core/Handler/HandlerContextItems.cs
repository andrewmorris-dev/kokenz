namespace Kokenz.Web.Platform.Core.Handler;

/// <summary>
/// Provides shared keys for storing handler context metadata in request-scoped containers.
/// </summary>
public static class HandlerContextItems
{
    /// <summary>
    /// Key used when storing <see cref="HandlerContext"/> in <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/>.
    /// </summary>
    public const string HttpContextKey = "__Kokenz.handler-context";
}
