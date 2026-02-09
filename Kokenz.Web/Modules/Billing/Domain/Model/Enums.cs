namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Defines the type of billing plan.
/// </summary>
public enum PlanType
{
    /// <summary>
    /// A recurring subscription plan.
    /// </summary>
    Subscription,
    /// <summary>
    /// A one-time purchase plan.
    /// </summary>
    OneTime
}

/// <summary>
/// Defines the billing interval for a plan price.
/// </summary>
public enum PlanInterval
{
    /// <summary>
    /// Free offer (no payment provider required).
    /// </summary>
    Free,
    /// <summary>
    /// Monthly recurring subscription.
    /// </summary>
    Monthly,
    /// <summary>
    /// Annual recurring subscription.
    /// </summary>
    Annual,
    /// <summary>
    /// One-time purchase.
    /// </summary>
    OneTime
}

/// <summary>
/// Defines the channel in which a plan/price/promotion is offered.
/// </summary>
public enum PlanChannel
{
    /// <summary>
    /// Web/desktop checkout channel.
    /// </summary>
    Web,
    /// <summary>
    /// iOS in-app purchase channel.
    /// </summary>
    Ios,
    /// <summary>
    /// Android in-app purchase channel.
    /// </summary>
    Android
}

/// <summary>
/// Payment provider backing a purchase/subscription/price.
/// </summary>
public enum PaymentProvider
{
    /// <summary>
    /// No provider (used for free offers and system-provisioned access).
    /// </summary>
    None,
    /// <summary>
    /// Stripe.
    /// </summary>
    Stripe,
    /// <summary>
    /// Apple (App Store).
    /// </summary>
    Apple,
    /// <summary>
    /// Google (Play Store).
    /// </summary>
    Google
}

/// <summary>
/// Normalized subscription status as understood by the Billing domain.
/// </summary>
public enum SubscriptionStatus
{
    /// <summary>
    /// Trial is active.
    /// </summary>
    Trialing,
    /// <summary>
    /// Subscription is active and in good standing.
    /// </summary>
    Active,
    /// <summary>
    /// Payment is past due or otherwise delinquent.
    /// </summary>
    PastDue,
    /// <summary>
    /// Subscription has been canceled.
    /// </summary>
    Canceled,
    /// <summary>
    /// Subscription has expired and is no longer active.
    /// </summary>
    Expired
}

/// <summary>
/// Normalized entitlement status as understood by the Billing domain.
/// </summary>
public enum EntitlementStatus
{
    /// <summary>
    /// Access is in a trial period.
    /// </summary>
    Trial,
    /// <summary>
    /// Access is active.
    /// </summary>
    Active,
    /// <summary>
    /// Access has expired.
    /// </summary>
    Expired,
    /// <summary>
    /// Access has been revoked (administratively or due to plan/source changes).
    /// </summary>
    Revoked
}

/// <summary>
/// Processing status for stored provider webhook events.
/// </summary>
public enum ProviderEventStatus
{
    /// <summary>
    /// Event was received and is awaiting processing.
    /// </summary>
    Received = 0,
    /// <summary>
    /// Event was processed successfully.
    /// </summary>
    Processed = 1,
    /// <summary>
    /// Event was intentionally ignored (unsupported or irrelevant).
    /// </summary>
    Ignored = 2,
    /// <summary>
    /// Event processing failed and may be retried.
    /// </summary>
    Failed = 3,
    /// <summary>
    /// Event is currently being processed by a worker.
    /// </summary>
    Processing = 4
}
