namespace Kokenz.Web.Shared.Auth.Signup;

public class SetSignupIntentCheckout
{
    public sealed record Request(
        Guid? IntentId,
        string? Email,
        string? CheckoutSessionId,
        string? CheckoutUrl);

    public sealed record Response(Guid? IntentId, bool Updated);
}
