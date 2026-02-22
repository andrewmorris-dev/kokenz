using System.Net;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Wallet;

/// <summary>
/// HTTP transport implementation of <see cref="IWalletService"/>.
/// </summary>
/// <remarks>
/// This implementation calls the Gateway BFF endpoints and expects <see cref="Result{T}"/> envelope responses.
/// </remarks>
internal sealed class HttpWalletService(HttpClient httpClient) : IWalletService
{
    private const string MyLedgerEndpoint = "/api/gateway/wallet/me";
    private const string ChildLedgerEndpoint = "/api/gateway/wallet/children";
    private const string RedemptionsEndpoint = "/api/gateway/wallet/redemptions";
    private const string ReconcileChildBalanceEndpointSuffix = "reconcile-balance";

    public async Task<Result<WalletLedgerModel>> GetMyLedger(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{MyLedgerEndpoint}?take={take}";

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletLedgerModel>(
                response,
                "Failed to load wallet ledger.",
                "Wallet ledger response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletLedgerModel>("Failed to load wallet ledger.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletLedgerModel>("Failed to load wallet ledger.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletLedgerModel>> GetChildLedger(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{ChildLedgerEndpoint}/{childProfileId:D}?take={take}";

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletLedgerModel>(
                response,
                "Failed to load child wallet ledger.",
                "Child wallet ledger response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletLedgerModel>("Failed to load child wallet ledger.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletLedgerModel>("Failed to load child wallet ledger.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletAdjustmentResponse>> AdjustChildTokens(
        Guid childProfileId,
        int amount,
        string reason,
        string? referenceType = null,
        Guid? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{ChildLedgerEndpoint}/{childProfileId:D}/adjustments";

        var body = new AdjustBody(amount, reason ?? string.Empty, referenceType, referenceId);
        try
        {
            using var response = await httpClient.PostAsJsonAsync(endpoint, body, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletAdjustmentResponse>(
                response,
                "Failed to adjust tokens.",
                "Token adjustment response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletAdjustmentResponse>("Failed to adjust tokens.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletAdjustmentResponse>("Failed to adjust tokens.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    private sealed record AdjustBody(int Amount, string Reason, string? ReferenceType, Guid? ReferenceId);

    public async Task<Result<WalletBalanceReconciliationModel>> ReconcileChildBalance(
        Guid childProfileId,
        bool verifyLedger = true,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{ChildLedgerEndpoint}/{childProfileId:D}/{ReconcileChildBalanceEndpointSuffix}?verifyLedger={verifyLedger}";

        try
        {
            using var response = await httpClient.PostAsync(endpoint, content: null, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletBalanceReconciliationModel>(
                response,
                "Failed to reconcile wallet balance.",
                "Reconcile wallet balance response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletBalanceReconciliationModel>(
                "Failed to reconcile wallet balance.",
                ex.Message,
                HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletBalanceReconciliationModel>(
                "Failed to reconcile wallet balance.",
                ex.Message,
                HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionModel>> RedeemGoal(Guid goalId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(RedemptionsEndpoint, new RedeemBody(goalId), cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionModel>(
                response,
                "Failed to redeem goal.",
                "Redemption response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to redeem goal.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to redeem goal.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionModel>> GrantGoalRedemption(
        Guid childProfileId,
        Guid goalId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/children/{childProfileId:D}/grant";

        try
        {
            using var response = await httpClient.PostAsJsonAsync(endpoint, new GrantBody(goalId, tokensToCharge, overrideReason), cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionModel>(
                response,
                "Failed to grant redemption.",
                "Grant redemption response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to grant redemption.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to grant redemption.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionModel>> ApproveRedemption(
        Guid redemptionId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/{redemptionId:D}/approve";

        try
        {
            using var response = await httpClient.PostAsJsonAsync(endpoint, new ApproveBody(tokensToCharge, overrideReason), cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionModel>(
                response,
                "Failed to approve redemption.",
                "Approve redemption response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to approve redemption.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to approve redemption.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionModel>> RejectRedemption(
        Guid redemptionId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/{redemptionId:D}/reject";

        try
        {
            using var response = await httpClient.PostAsJsonAsync(endpoint, new RejectBody(reason), cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionModel>(
                response,
                "Failed to reject redemption.",
                "Reject redemption response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to reject redemption.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionModel>("Failed to reject redemption.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionsListModel>> GetMyRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/me?take={take}";

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionsListModel>(
                response,
                "Failed to load redemptions.",
                "Redemptions response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load redemptions.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load redemptions.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionsListModel>> GetChildRedemptions(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/children/{childProfileId:D}?take={take}";

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionsListModel>(
                response,
                "Failed to load child redemptions.",
                "Child redemptions response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load child redemptions.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load child redemptions.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    public async Task<Result<WalletRedemptionsListModel>> GetPendingRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/pending?take={take}";

        try
        {
            using var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return await ReadEnvelopeOrProblem<WalletRedemptionsListModel>(
                response,
                "Failed to load pending redemptions.",
                "Pending redemptions response was empty.",
                cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load pending redemptions.", ex.Message, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return BuildTransportFailure<WalletRedemptionsListModel>("Failed to load pending redemptions.", ex.Message, HttpStatusCode.ServiceUnavailable);
        }
    }

    private static async Task<Result<T>> ReadEnvelopeOrProblem<T>(
        HttpResponseMessage response,
        string title,
        string emptyDetail,
        CancellationToken cancellationToken)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<Result<T>>(cancellationToken: cancellationToken);
            if (payload is not null)
            {
                return payload;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var statusCode = response.IsSuccessStatusCode
                ? HttpStatusCode.InternalServerError
                : response.StatusCode;

            return BuildTransportFailure<T>(title, $"{emptyDetail} ({ex.GetType().Name}).", statusCode);
        }

        var fallbackStatusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        return BuildTransportFailure<T>(title, emptyDetail, fallbackStatusCode);
    }

    private static Result<T> BuildTransportFailure<T>(string title, string detail, HttpStatusCode statusCode)
        => Result<T>.Failure(new ResultProblem(title, detail, (int)statusCode));

    private sealed record RedeemBody(Guid GoalId);
    private sealed record GrantBody(Guid GoalId, int? TokensToCharge, string? OverrideReason);
    private sealed record ApproveBody(int? TokensToCharge, string? OverrideReason);
    private sealed record RejectBody(string? Reason);
}
