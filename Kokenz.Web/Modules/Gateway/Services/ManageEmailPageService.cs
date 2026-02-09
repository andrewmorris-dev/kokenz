using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Users;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class ManageEmailPageService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers,
    ILogger<ManageEmailPageService> logger)
    : IManageEmailPageService
{
    private const string VerificationMessage = "Verification email sent. Please check your email.";
    private const string ChangeMessage = "Confirmation link to change email sent. Please check your email.";

    public async Task<Result<ManageEmailResponse>> SendVerificationAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>(
                new ResendEmailConfirmation.Request(email, baseUrl ?? string.Empty),
                cancellationToken);

            return Result<ManageEmailResponse>.Success(new ManageEmailResponse(VerificationMessage));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to send verification email to {Email}.", email);
            }

            return GatewayResultMapper.FromException<ManageEmailResponse>(
                ex,
                problemMappers,
                "Unable to send verification email.");
        }
    }

    public async Task<Result<ManageEmailResponse>> SendChangeAsync(
        string newEmail,
        string? baseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<RequestEmailChangeConfirmation.Request, RequestEmailChangeConfirmation.Response>(
                new RequestEmailChangeConfirmation.Request(newEmail, baseUrl ?? string.Empty),
                cancellationToken);

            return Result<ManageEmailResponse>.Success(new ManageEmailResponse(ChangeMessage));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to send change email confirmation to {Email}.", newEmail);
            }

            return GatewayResultMapper.FromException<ManageEmailResponse>(
                ex,
                problemMappers,
                "Unable to send change email confirmation.");
        }
    }
}
