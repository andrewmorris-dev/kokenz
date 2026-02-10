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

    public async Task<Result<WalletLedgerModel>> GetMyLedger(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{MyLedgerEndpoint}?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletLedgerModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load wallet ledger.",
            "Wallet ledger response was empty.",
            (int)statusCode);

        return Result<WalletLedgerModel>.Failure(problem);
    }

    public async Task<Result<WalletLedgerModel>> GetChildLedger(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{ChildLedgerEndpoint}/{childProfileId:D}?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletLedgerModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load child wallet ledger.",
            "Child wallet ledger response was empty.",
            (int)statusCode);

        return Result<WalletLedgerModel>.Failure(problem);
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
        using var response = await httpClient.PostAsJsonAsync(endpoint, body, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletAdjustmentResponse>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to adjust tokens.",
            "Token adjustment response was empty.",
            (int)statusCode);

        return Result<WalletAdjustmentResponse>.Failure(problem);
    }

    private sealed record AdjustBody(int Amount, string Reason, string? ReferenceType, Guid? ReferenceId);

    public async Task<Result<WalletRedemptionModel>> RedeemGoal(Guid goalId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(RedemptionsEndpoint, new RedeemBody(goalId), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to redeem goal.",
            "Redemption response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionModel>> GrantGoalRedemption(
        Guid childProfileId,
        Guid goalId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/children/{childProfileId:D}/grant";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new GrantBody(goalId, tokensToCharge, overrideReason), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to grant redemption.",
            "Grant redemption response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionModel>> ApproveRedemption(
        Guid redemptionId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/{redemptionId:D}/approve";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new ApproveBody(tokensToCharge, overrideReason), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to approve redemption.",
            "Approve redemption response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionModel>> RejectRedemption(
        Guid redemptionId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/{redemptionId:D}/reject";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new RejectBody(reason), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to reject redemption.",
            "Reject redemption response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionsListModel>> GetMyRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/me?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionsListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load redemptions.",
            "Redemptions response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionsListModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionsListModel>> GetChildRedemptions(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/children/{childProfileId:D}?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionsListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load child redemptions.",
            "Child redemptions response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionsListModel>.Failure(problem);
    }

    public async Task<Result<WalletRedemptionsListModel>> GetPendingRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{RedemptionsEndpoint}/pending?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<WalletRedemptionsListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load pending redemptions.",
            "Pending redemptions response was empty.",
            (int)statusCode);

        return Result<WalletRedemptionsListModel>.Failure(problem);
    }

    private sealed record RedeemBody(Guid GoalId);
    private sealed record GrantBody(Guid GoalId, int? TokensToCharge, string? OverrideReason);
    private sealed record ApproveBody(int? TokensToCharge, string? OverrideReason);
    private sealed record RejectBody(string? Reason);
}
