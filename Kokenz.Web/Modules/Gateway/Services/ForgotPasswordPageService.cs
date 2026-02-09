using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Users;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class ForgotPasswordPageService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers,
    ILogger<ForgotPasswordPageService> logger)
    : IForgotPasswordPageService
{
    private const string DefaultMessage = "If an account exists, a reset link has been sent.";

    public async Task<Result<ForgotPasswordResponse>> SendAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>(
                new RequestPasswordResetLink.Request(email, baseUrl ?? string.Empty),
                cancellationToken);

            return Result<ForgotPasswordResponse>.Success(new ForgotPasswordResponse(DefaultMessage));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to request password reset link for {Email}.", email);
            }

            return GatewayResultMapper.FromException<ForgotPasswordResponse>(
                ex,
                problemMappers,
                "Unable to send password reset link.");
        }
    }
}
