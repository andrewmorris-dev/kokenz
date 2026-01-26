namespace Kokenz.Web.Modules.Billing.Domain.Model;

public enum PlanType
{
    Subscription,
    OneTime
}

public enum PlanInterval
{
    Free,
    Monthly,
    Annual,
    OneTime
}

public enum PlanChannel
{
    Web,
    Ios,
    Android
}

public enum PaymentProvider
{
    None,
    Stripe,
    Apple,
    Google
}

public enum SubscriptionStatus
{
    Trialing,
    Active,
    PastDue,
    Canceled,
    Expired
}

public enum EntitlementStatus
{
    Trial,
    Active,
    Expired,
    Revoked
}

public enum ProviderEventStatus
{
    Received = 0,
    Processed = 1,
    Ignored = 2,
    Failed = 3,
    Processing = 4
}
