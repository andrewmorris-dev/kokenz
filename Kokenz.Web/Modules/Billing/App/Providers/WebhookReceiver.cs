using System.Text;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Modules.Billing.App.Providers;

/// <summary>
/// Receives payment-provider webhook callbacks and routes them to the appropriate provider-specific handler.
/// </summary>
/// <remarks>
/// The receiver reads the raw request body and passes a header dictionary through to the provider handler so it can
/// perform signature verification. The endpoint intentionally disables antiforgery because providers cannot send CSRF
/// tokens.
/// </remarks>
internal class WebhookReceiver : Kokenz.Web.Shared.Billing.Providers.ProviderWebhook
{
    /// <summary>
    /// API endpoint for provider webhooks.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/billing/webhooks/{provider}", async (
                    HttpRequest request,
                    [FromRoute] string provider,
                    IHostEnvironment environment,
                    HandlerInvoker handler,
                    CancellationToken cancellationToken) =>
                {
                    string payload;
                    using (var reader = new StreamReader(request.Body, Encoding.UTF8))
                    {
                        payload = await reader.ReadToEndAsync(cancellationToken);
                    }

                    var headers = request.Headers.ToDictionary(
                        header => header.Key,
                        header => header.Value.ToString(),
                        StringComparer.OrdinalIgnoreCase);

                    var result = await handler.Execute<Request, ProviderWebhookResult>(
                        new Request(provider, payload, headers),
                        cancellationToken);

                    return result.Status switch
                    {
                        ProviderWebhookStatus.Processed => Results.Ok(new Response("processed")),
                        ProviderWebhookStatus.Duplicate => Results.Ok(new Response("duplicate")),
                        ProviderWebhookStatus.Ignored => Results.Ok(new Response("ignored")),
                        ProviderWebhookStatus.InvalidSignature => Results.BadRequest(new { error = result.Message ?? "Invalid signature." }),
                        ProviderWebhookStatus.InvalidPayload => Results.BadRequest(new { error = result.Message ?? "Invalid payload." }),
                        ProviderWebhookStatus.Failed => environment.IsDevelopment()
                            ? Results.Problem(
                                title: "Webhook failed.",
                                detail: result.Message ?? "An unexpected error occurred.",
                                statusCode: StatusCodes.Status500InternalServerError)
                            : Results.StatusCode(StatusCodes.Status500InternalServerError),
                        _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
                    };
                })
                .WithModuleName<WebhookReceiver>()
                .WithTags("Billing")
                .DisableAntiforgery();
        }
    }

    /// <summary>
    /// Handler that validates the provider name and forwards the request to the matching webhook handler.
    /// </summary>
    internal sealed class Handler(IEnumerable<IPaymentProviderWebhookHandler> handlers)
        : IHandler<Request, ProviderWebhookResult>
    {
        /// <summary>
        /// Selects a provider handler and executes it, returning a normalized webhook result.
        /// </summary>
        public Task<ProviderWebhookResult> Execute(Request request, CancellationToken cancellationToken)
        {
            var providerName = request.Provider?.Trim();
            if (string.IsNullOrWhiteSpace(providerName) ||
                !Enum.TryParse<PaymentProvider>(providerName, true, out var provider) ||
                provider == PaymentProvider.None)
            {
                return Task.FromResult(new ProviderWebhookResult(
                    ProviderWebhookStatus.InvalidPayload,
                    "Provider is invalid."));
            }

            var handler = handlers.FirstOrDefault(candidate => candidate.Provider == provider);
            if (handler is null)
            {
                return Task.FromResult(new ProviderWebhookResult(
                    ProviderWebhookStatus.InvalidPayload,
                    $"Provider '{providerName}' is not supported."));
            }

            return handler.HandleAsync(
                new ProviderWebhookRequest(provider, request.Payload, request.Headers),
                cancellationToken);
        }
    }
}
