using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Users;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class ResendEmailConfirmationPageService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers,
    ILogger<ResendEmailConfirmationPageService> logger)
    : IResendEmailConfirmationPageService
{
    private const string DefaultMessage = "Verification email sent. Please check your email.";

    public async Task<Result<ResendEmailConfirmationResponse>> SendAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>(
                new ResendEmailConfirmation.Request(email, baseUrl ?? string.Empty),
                cancellationToken);

            return Result<ResendEmailConfirmationResponse>.Success(
                new ResendEmailConfirmationResponse(DefaultMessage));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to resend confirmation email for {Email}.", email);
            }

            return GatewayResultMapper.FromException<ResendEmailConfirmationResponse>(
                ex,
                problemMappers,
                "Unable to resend confirmation email.");
        }
    }
}
