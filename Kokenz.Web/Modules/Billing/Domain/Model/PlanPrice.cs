using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Represents a purchasable offer for a plan (amount, currency, provider, and availability window).
/// </summary>
/// <remarks>
/// Plan prices are constrained so that offers for the same plan/interval/channel/currency do not overlap in time.
/// Provider identifiers (product/price ids) are stored when applicable to support checkout and catalog sync.
/// </remarks>
public sealed class PlanPrice : EntityWithAuditAndStatus<Guid>
{
    public Guid PlanId { get; private set; }
    public PlanInterval Interval { get; private set; }
    public PlanChannel Channel { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public int AmountCents { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string? ProviderProductId { get; private set; }
    public string? ProviderPriceId { get; private set; }
    public DateTimeOffset? StartsOn { get; private set; }
    public DateTimeOffset? EndsOn { get; private set; }

    /// <summary>
    /// Creates a new plan price with a generated id and emits a <see cref="PlanPriceCreated"/> domain event.
    /// </summary>
    public static PlanPrice Create(
        Guid planId,
        PlanInterval interval,
        PlanChannel channel,
        string currency,
        int amountCents,
        PaymentProvider provider,
        string? providerProductId,
        string? providerPriceId,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        return CreateInternal(
            Guid.CreateVersion7(),
            planId,
            interval,
            channel,
            currency,
            amountCents,
            provider,
            providerProductId,
            providerPriceId,
            startsOn,
            endsOn);
    }

    /// <summary>
    /// Creates a seeded plan price with a known id (used by seeders/migrations).
    /// </summary>
    internal static PlanPrice CreateSeeded(
        Guid id,
        Guid planId,
        PlanInterval interval,
        PlanChannel channel,
        string currency,
        int amountCents,
        PaymentProvider provider,
        string? providerProductId,
        string? providerPriceId,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        return CreateInternal(
            id,
            planId,
            interval,
            channel,
            currency,
            amountCents,
            provider,
            providerProductId,
            providerPriceId,
            startsOn,
            endsOn);
    }

    private static PlanPrice CreateInternal(
        Guid id,
        Guid planId,
        PlanInterval interval,
        PlanChannel channel,
        string currency,
        int amountCents,
        PaymentProvider provider,
        string? providerProductId,
        string? providerPriceId,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Plan price id is required.", nameof(id));
        }

        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        var trimmedCurrency = currency.Trim().ToUpperInvariant();
        if (trimmedCurrency.Length != Rules.CurrencyLength)
        {
            throw new ArgumentException($"Currency must be {Rules.CurrencyLength} characters.", nameof(currency));
        }

        if (amountCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "Amount must be 0 or greater.");
        }

        if (provider == PaymentProvider.None && amountCents > 0)
        {
            throw new ArgumentException("Provider is required for non-free prices.", nameof(provider));
        }

        if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
        {
            throw new ArgumentException("StartsOn must be earlier than EndsOn.", nameof(startsOn));
        }

        ValidateProviderIds(provider, providerProductId, providerPriceId);

        return new PlanPrice
        {
            Id = id,
            PlanId = planId,
            Interval = interval,
            Channel = channel,
            Currency = trimmedCurrency,
            AmountCents = amountCents,
            Provider = provider,
            ProviderProductId = providerProductId?.Trim(),
            ProviderPriceId = providerPriceId?.Trim(),
            StartsOn = startsOn,
            EndsOn = endsOn
        }.WithEvent();
    }

    private PlanPrice WithEvent()
    {
        AddEvent(new PlanPriceCreated(
            Id,
            PlanId,
            Interval,
            Channel,
            Currency,
            AmountCents,
            Provider,
            ProviderProductId,
            ProviderPriceId,
            StartsOn,
            EndsOn));

        return this;
    }

    /// <summary>
    /// Updates the currency and amount for the offer.
    /// </summary>
    public void UpdatePricing(string currency, int amountCents)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        var trimmedCurrency = currency.Trim().ToUpperInvariant();
        if (trimmedCurrency.Length != Rules.CurrencyLength)
        {
            throw new ArgumentException($"Currency must be {Rules.CurrencyLength} characters.", nameof(currency));
        }

        if (amountCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountCents), "Amount must be 0 or greater.");
        }

        if (Provider == PaymentProvider.None && amountCents > 0)
        {
            throw new ArgumentException("Provider is required for non-free prices.", nameof(amountCents));
        }

        Currency = trimmedCurrency;
        AmountCents = amountCents;
    }

    /// <summary>
    /// Updates provider identifiers for the plan price and emits a <see cref="PlanPriceProviderLinked"/> domain event when changed.
    /// </summary>
    public void UpdateProviderIds(string? providerProductId, string? providerPriceId)
    {
        ValidateProviderIds(Provider, providerProductId, providerPriceId);

        var normalizedProductId = providerProductId?.Trim();
        var normalizedPriceId = providerPriceId?.Trim();

        if (ProviderProductId == normalizedProductId && ProviderPriceId == normalizedPriceId)
        {
            return;
        }

        ProviderProductId = normalizedProductId;
        ProviderPriceId = normalizedPriceId;

        AddEvent(new PlanPriceProviderLinked(Id, PlanId, Provider, ProviderProductId, ProviderPriceId));
    }

    /// <summary>
    /// Updates the availability window and emits a <see cref="PlanPriceWindowChanged"/> domain event when changed.
    /// </summary>
    public void UpdateDates(DateTimeOffset? startsOn, DateTimeOffset? endsOn)
    {
        if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
        {
            throw new ArgumentException("StartsOn must be earlier than EndsOn.", nameof(startsOn));
        }

        if (StartsOn == startsOn && EndsOn == endsOn)
        {
            return;
        }

        StartsOn = startsOn;
        EndsOn = endsOn;

        AddEvent(new PlanPriceWindowChanged(Id, PlanId, StartsOn, EndsOn));
    }

    /// <summary>
    /// Determines whether two start/end windows overlap.
    /// </summary>
    public static bool WindowsOverlap(
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn,
        DateTimeOffset? otherStartsOn,
        DateTimeOffset? otherEndsOn)
    {
        if (endsOn.HasValue && otherStartsOn.HasValue && otherStartsOn.Value >= endsOn.Value)
        {
            return false;
        }

        if (otherEndsOn.HasValue && startsOn.HasValue && startsOn.Value >= otherEndsOn.Value)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Activates the plan price and emits a <see cref="PlanPriceActivated"/> domain event when transitioning from inactive to active.
    /// </summary>
    public override void Activate(Guid? userId = null)
    {
        var wasInactive = InactivatedOn is not null;
        base.Activate(userId);

        if (wasInactive && InactivatedOn is null)
        {
            AddEvent(new PlanPriceActivated(Id, PlanId));
        }
    }

    /// <summary>
    /// Deactivates the plan price and emits a <see cref="PlanPriceDeactivated"/> domain event when transitioning from active to inactive.
    /// </summary>
    public override void Deactivate(Guid? userId = null)
    {
        var wasActive = InactivatedOn is null;
        base.Deactivate(userId);

        if (wasActive && InactivatedOn is not null)
        {
            AddEvent(new PlanPriceDeactivated(Id, PlanId));
        }
    }

    private static void ValidateProviderIds(
        PaymentProvider provider,
        string? providerProductId,
        string? providerPriceId)
    {
        if (provider == PaymentProvider.None)
        {
            if (!string.IsNullOrWhiteSpace(providerProductId) || !string.IsNullOrWhiteSpace(providerPriceId))
            {
                throw new ArgumentException("Provider ids must be empty when provider is None.");
            }

            return;
        }
        if (!string.IsNullOrWhiteSpace(providerProductId) && providerProductId.Length > Rules.ProviderIdMaxLength)
        {
            throw new ArgumentException($"Provider product id cannot exceed {Rules.ProviderIdMaxLength} characters.", nameof(providerProductId));
        }

        if (!string.IsNullOrWhiteSpace(providerPriceId) && providerPriceId.Length > Rules.ProviderIdMaxLength)
        {
            throw new ArgumentException($"Provider price id cannot exceed {Rules.ProviderIdMaxLength} characters.", nameof(providerPriceId));
        }
    }

    public static class Rules
    {
        public const int CurrencyLength = 3;
        public const int ProviderIdMaxLength = 128;
    }
}
