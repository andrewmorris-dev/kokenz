namespace Kokenz.Web.Shared.Auth.Signup;

public class SetAccountAccess
{
    public sealed record Request(
        Guid UserId,
        AccountAccessStatus Status,
        string? Reason,
        string? CheckoutSessionId);

    public sealed record Response(Guid AccountAccessId, AccountAccessStatus Status);
}
