namespace Kokenz.Web.Client.Services;

public sealed record CreateSignupCheckoutCommand(
    Guid? SignupIntentId,
    string? Email,
    string? PlanKey,
    string? PlanInterval,
    Guid? PlanPriceId,
    string? ReturnUrl);