namespace Kokenz.Web.Modules.Auth.Domain.Model;

public enum SignupIntentStatus
{
    Pending = 0,
    CheckoutStarted = 1,
    Completed = 2,
    Abandoned = 3
}
