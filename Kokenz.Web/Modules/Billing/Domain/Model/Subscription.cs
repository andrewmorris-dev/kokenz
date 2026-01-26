using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

public sealed class Subscription : EntityWithAudit<Guid>
{
    public Guid UserId { get; private set; }
    public Guid PlanId { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string ProviderSubscriptionId { get; private set; } = string.Empty;
    public SubscriptionStatus Status { get; private set; }
    public DateTimeOffset CurrentPeriodStartsOn { get; private set; }
    public DateTimeOffset CurrentPeriodEndsOn { get; private set; }
    public DateTimeOffset? CanceledOn { get; private set; }

    public static Subscription Create(
        Guid userId,
        Guid planId,
        PaymentProvider provider,
        string providerSubscriptionId,
        SubscriptionStatus status,
        DateTimeOffset currentPeriodStartsOn,
        DateTimeOffset currentPeriodEndsOn,
        DateTimeOffset? canceledOn)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (provider == PaymentProvider.None)
        {
            throw new ArgumentException("Provider is required.", nameof(provider));
        }

        if (string.IsNullOrWhiteSpace(providerSubscriptionId))
        {
            throw new ArgumentException("Provider subscription id is required.", nameof(providerSubscriptionId));
        }

        if (providerSubscriptionId.Length > Rules.ProviderIdMaxLength)
        {
            throw new ArgumentException(
                $"Provider subscription id cannot exceed {Rules.ProviderIdMaxLength} characters.",
                nameof(providerSubscriptionId));
        }

        if (currentPeriodEndsOn <= currentPeriodStartsOn)
        {
            throw new ArgumentException("Current period end must be after the start.", nameof(currentPeriodEndsOn));
        }

        var subscription = new Subscription
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            PlanId = planId,
            Provider = provider,
            ProviderSubscriptionId = providerSubscriptionId.Trim(),
            Status = status,
            CurrentPeriodStartsOn = currentPeriodStartsOn,
            CurrentPeriodEndsOn = currentPeriodEndsOn,
            CanceledOn = canceledOn
        };

        subscription.AddStatusEvent(subscription.Status);

        return subscription;
    }

    public void UpdateStatus(SubscriptionStatus status, DateTimeOffset? canceledOn)
    {
        if (Status == status && CanceledOn == canceledOn)
        {
            return;
        }

        Status = status;
        CanceledOn = canceledOn;

        AddStatusEvent(Status);
    }

    public void UpdatePeriod(DateTimeOffset currentPeriodStartsOn, DateTimeOffset currentPeriodEndsOn)
    {
        if (currentPeriodEndsOn <= currentPeriodStartsOn)
        {
            throw new ArgumentException("Current period end must be after the start.", nameof(currentPeriodEndsOn));
        }

        if (CurrentPeriodStartsOn == currentPeriodStartsOn && CurrentPeriodEndsOn == currentPeriodEndsOn)
        {
            return;
        }

        CurrentPeriodStartsOn = currentPeriodStartsOn;
        CurrentPeriodEndsOn = currentPeriodEndsOn;

        AddEvent(new SubscriptionRenewed(
            Id,
            UserId,
            PlanId,
            Provider,
            ProviderSubscriptionId,
            CurrentPeriodStartsOn,
            CurrentPeriodEndsOn));
    }

    public void ChangePlan(Guid planId)
    {
        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (PlanId == planId)
        {
            return;
        }

        var previousPlanId = PlanId;
        PlanId = planId;

        AddEvent(new SubscriptionPlanChanged(
            Id,
            UserId,
            previousPlanId,
            PlanId,
            Provider,
            ProviderSubscriptionId));
    }

    private void AddStatusEvent(SubscriptionStatus status)
    {
        switch (status)
        {
            case SubscriptionStatus.Trialing:
                AddEvent(new SubscriptionTrialStarted(
                    Id,
                    UserId,
                    PlanId,
                    Provider,
                    ProviderSubscriptionId,
                    CurrentPeriodStartsOn,
                    CurrentPeriodEndsOn));
                break;
            case SubscriptionStatus.Active:
                AddEvent(new SubscriptionActivated(
                    Id,
                    UserId,
                    PlanId,
                    Provider,
                    ProviderSubscriptionId,
                    CurrentPeriodStartsOn,
                    CurrentPeriodEndsOn));
                break;
            case SubscriptionStatus.PastDue:
                AddEvent(new SubscriptionPastDue(
                    Id,
                    UserId,
                    PlanId,
                    Provider,
                    ProviderSubscriptionId,
                    CurrentPeriodStartsOn,
                    CurrentPeriodEndsOn));
                break;
            case SubscriptionStatus.Canceled:
                AddEvent(new SubscriptionCanceled(
                    Id,
                    UserId,
                    PlanId,
                    Provider,
                    ProviderSubscriptionId,
                    CurrentPeriodStartsOn,
                    CurrentPeriodEndsOn,
                    CanceledOn));
                break;
            case SubscriptionStatus.Expired:
                AddEvent(new SubscriptionExpired(
                    Id,
                    UserId,
                    PlanId,
                    Provider,
                    ProviderSubscriptionId,
                    CurrentPeriodStartsOn,
                    CurrentPeriodEndsOn));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown subscription status.");
        }
    }

    public static class Rules
    {
        public const int ProviderIdMaxLength = 128;
    }
}
