namespace Kokenz.Web.Shared.Billing.Entitlements;

/// <summary>
/// Describes the outcome of an attempt to provision a free entitlement for a user.
/// </summary>
public enum ProvisionFreeEntitlementOutcome
{
    /// <summary>
    /// A new free entitlement was created for the user.
    /// </summary>
    Provisioned,
    /// <summary>
    /// The user already has an active (or trial) entitlement for the requested plan.
    /// </summary>
    AlreadyProvisioned,
    /// <summary>
    /// The resolved plan price is not a free offer and cannot be provisioned without checkout.
    /// </summary>
    NotFree,
    /// <summary>
    /// The requested plan key did not resolve to a plan.
    /// </summary>
    PlanNotFound,
    /// <summary>
    /// The requested price (by id or by plan+interval) did not resolve to an active offer.
    /// </summary>
    PriceNotFound,
    /// <summary>
    /// The request was missing required information or contained invalid values.
    /// </summary>
    InvalidRequest
}

/// <summary>
/// Defines the shared request/response contract for provisioning a free entitlement.
/// </summary>
/// <remarks>
/// This contract supports scenarios where access is granted without a payment provider (for example a free tier).
/// The request can identify the target offer either by <c>PlanPriceId</c> or by <c>PlanKey</c>/<c>PlanInterval</c>.
/// </remarks>
public class ProvisionFreeEntitlement
{
    /// <summary>
    /// Request to provision an entitlement from a free plan price.
    /// </summary>
    /// <param name="UserId">The user id to provision access for.</param>
    /// <param name="PlanKey">Optional plan key used to resolve the plan when <paramref name="PlanPriceId"/> is not provided.</param>
    /// <param name="PlanInterval">Optional interval used to resolve a plan price (for example free, monthly).</param>
    /// <param name="PlanPriceId">Optional explicit plan price id to provision against.</param>
    public sealed record Request(
        Guid UserId,
        string? PlanKey,
        string? PlanInterval,
        Guid? PlanPriceId);

    /// <summary>
    /// Result of a provisioning attempt.
    /// </summary>
    /// <param name="Outcome">The outcome of the operation.</param>
    public sealed record Response(ProvisionFreeEntitlementOutcome Outcome);
}
