namespace Kokenz.Web.Shared.Billing.Checkout;

public class CreateCheckoutSession
{
    public sealed record Request(
        Guid UserId,
        Guid PlanPriceId,
        string SuccessUrl,
        string CancelUrl,
        Guid? SignupIntentId,
        string? CustomerEmail);

    public sealed record Response(string Url, string SessionId, string? CustomerId);
}
