namespace Kokenz.Web.Shared.Billing.Entitlements;

public enum ProvisionFreeEntitlementOutcome
{
    Provisioned,
    AlreadyProvisioned,
    NotFree,
    PlanNotFound,
    PriceNotFound,
    InvalidRequest
}

public class ProvisionFreeEntitlement
{
    public sealed record Request(
        Guid UserId,
        string? PlanKey,
        string? PlanInterval,
        Guid? PlanPriceId);

    public sealed record Response(ProvisionFreeEntitlementOutcome Outcome);
}
