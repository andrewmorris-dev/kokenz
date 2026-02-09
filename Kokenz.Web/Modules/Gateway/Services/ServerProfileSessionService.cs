using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Profiles;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class ServerProfileSessionService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers) : IProfileSessionService
{
    public async Task<Result<SelectProfileResult>> SelectProfileAsync(
        Guid profileId,
        string? pin = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await handler.Execute<SelectProfile.Request, SelectProfile.Response>(
                new SelectProfile.Request(profileId, pin),
                cancellationToken);

            var result = new SelectProfileResult(
                response.ProfileId,
                ProfileTypeExtensions.FromApi(response.ProfileType),
                response.DeviceSessionToken,
                response.ParentVerifiedUntilUtc);

            return Result<SelectProfileResult>.Success(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return GatewayResultMapper.FromException<SelectProfileResult>(
                ex,
                problemMappers,
                fallbackTitle: "Profile selection failed.");
        }
    }

    public async Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<LockProfileSelection.Request, LockProfileSelection.Response>(
                new LockProfileSelection.Request(),
                cancellationToken);

            return Result<LockProfileResult>.Success(new LockProfileResult());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return GatewayResultMapper.FromException<LockProfileResult>(
                ex,
                problemMappers,
                fallbackTitle: "Lock failed.");
        }
    }

    public async Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await handler.Execute<RequestParentPinReset.Request, RequestParentPinReset.Response>(
                new RequestParentPinReset.Request(email),
                cancellationToken);

            return Result<ParentPinResetRequestedResult>.Success(new ParentPinResetRequestedResult());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return GatewayResultMapper.FromException<ParentPinResetRequestedResult>(
                ex,
                problemMappers,
                fallbackTitle: "PIN reset request failed.");
        }
    }

    public async Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(
        string email,
        string token,
        string newPin,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await handler.Execute<ConfirmParentPinReset.Request, ConfirmParentPinReset.Response>(
                new ConfirmParentPinReset.Request(email, token, newPin),
                cancellationToken);

            return Result<ParentPinResetConfirmedResult>.Success(new ParentPinResetConfirmedResult(response.ProfileId));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return GatewayResultMapper.FromException<ParentPinResetConfirmedResult>(
                ex,
                problemMappers,
                fallbackTitle: "PIN reset failed.");
        }
    }
}

