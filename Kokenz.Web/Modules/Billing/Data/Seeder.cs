using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Kokenz.Web.Modules.Billing.Data;

/// <summary>
/// Seeds and maintains baseline billing catalog data (plans, prices, promotions) and supporting database constraints.
/// </summary>
/// <remarks>
/// Seeding is controlled by configuration (for example <c>Billing:Seed:AllowUpdates</c>) to prevent unintended
/// changes outside development/test environments. A database-level constraint is created to prevent overlapping
/// active plan price windows.
/// </remarks>
public sealed class Seeder : KokenzDbSeeder<Seeder, IModuleDb>
{
    /// <summary>
    /// Ensures database views/constraints required by the Billing module exist.
    /// </summary>
    protected override Task ApplyViews(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        => EnsurePlanPriceConstraintsAsync(db, cancellationToken);

    /// <summary>
    /// Seeds default plans, prices, and promotions used by the application.
    /// </summary>
    protected override async Task SeedData(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var allowUpdates = configuration.GetValue<bool>("Billing:Seed:AllowUpdates");

        var existingPlans = await db.Plans
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        if (existingPlans.Count > 0 && !allowUpdates)
        {
            return;
        }

        const string currency = "USD";

        const int familyMonthlyAmountCents = 899; //$8.99
        const int familyAnnualAmountCents = 8999; //$89.99
        const int familyPlusMonthlyAmountCents = 1299; //$12.99
        const int familyPlusAnnualAmountCents = 12999; //$129.99
        const int lifetimeAmountCents = 24999; //$249.99

        const string promotionLabel = "Best value";
        const string promotionNote = "Save with annual billing.";

        var definitions = BuildPlanDefinitions(
            promotionLabel,
            promotionNote,
            familyMonthlyAmountCents,
            familyAnnualAmountCents,
            familyPlusMonthlyAmountCents,
            familyPlusAnnualAmountCents,
            lifetimeAmountCents);

        var planLookup = existingPlans.ToDictionary(plan => plan.Key, StringComparer.OrdinalIgnoreCase);

        PlanChannel[] channels = [PlanChannel.Web, PlanChannel.Ios, PlanChannel.Android];

        foreach (var definition in definitions)
        {
            if (!planLookup.TryGetValue(definition.Key, out var plan))
            {
                var planId = CreatePlanId(definition.Key);
                plan = Plan.CreateSeeded(
                    planId,
                    definition.Key,
                    definition.DisplayName,
                    definition.Type,
                    definition.TrialDays,
                    definition.IsDefault);
                db.Plans.Add(plan);
                existingPlans.Add(plan);
                planLookup[definition.Key] = plan;
                continue;
            }

            if (!allowUpdates)
            {
                continue;
            }

            ApplyPlanUpdates(plan, definition);
        }

        if (allowUpdates)
        {
            DeactivateMissingPlans(existingPlans, definitions);
        }

        SetDefaultPlan(existingPlans, planLookup, definitions);

        var existingPrices = await db.PlanPrices
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var existingPromotions = await db.Promotions
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var targetPriceKeys = new HashSet<PlanPriceKey>();
        var targetPromotionKeys = new HashSet<PromotionKey>();
        var now = DateTimeOffset.UtcNow;

        foreach (var definition in definitions)
        {
            if (!planLookup.TryGetValue(definition.Key, out var plan))
            {
                continue;
            }

            foreach (var channel in channels)
            {
                foreach (var priceDefinition in definition.Prices)
                {
                    var targetProvider = priceDefinition.AmountCents == 0
                        ? PaymentProvider.None
                        : ResolveProvider(channel, configuration);
                    var providerProductId = targetProvider == PaymentProvider.None
                        ? null
                        : ResolveProviderProductId(configuration, channel, definition.Key, priceDefinition.Interval);
                    var providerPriceId = targetProvider == PaymentProvider.None
                        ? null
                        : ResolveProviderPriceId(configuration, channel, definition.Key, priceDefinition.Interval, targetProvider);

                    UpsertPlanPrice(
                        db,
                        existingPrices,
                        plan,
                        definition.Key,
                        priceDefinition,
                        channel,
                        currency,
                        targetProvider,
                        providerProductId,
                        providerPriceId,
                        allowUpdates,
                        now);

                    targetPriceKeys.Add(new PlanPriceKey(plan.Id, priceDefinition.Interval, channel, currency));
                }

                if (definition.Promotion is not null)
                {
                    UpsertPromotion(
                        db,
                        existingPromotions,
                        plan,
                        definition.Key,
                        channel,
                        definition.Promotion,
                        allowUpdates);
                    targetPromotionKeys.Add(new PromotionKey(plan.Id, channel));
                }
            }
        }

        if (allowUpdates)
        {
            DeactivateMissingPrices(existingPrices, targetPriceKeys);
            DeactivateMissingPromotions(existingPromotions, targetPromotionKeys);
        }
    }

    private static async Task EnsurePlanPriceConstraintsAsync(IModuleDb db, CancellationToken cancellationToken)
    {
        // Why: the EXCLUDE constraint uses a GiST index on a date range to prevent overlapping active offers.
        await db.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS btree_gist", cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            DO $$
            BEGIN
              IF NOT EXISTS (
                SELECT 1
                FROM pg_constraint
                WHERE conname = 'UX_PlanPrices_NoOverlap'
              ) THEN
                ALTER TABLE billing."PlanPrices"
                ADD CONSTRAINT "UX_PlanPrices_NoOverlap"
                EXCLUDE USING gist
                ("PlanId" WITH =, "Interval" WITH =, "Channel" WITH =, "Currency" WITH =, "OfferWindow" WITH &&)
                WHERE ("DeletedOn" IS NULL AND "InactivatedOn" IS NULL);
              END IF;
            END $$;
            """, cancellationToken);
    }

    private static PaymentProvider ResolveProvider(PlanChannel channel, IConfiguration configuration)
    {
        return channel switch
        {
            PlanChannel.Web => ResolveWebProvider(configuration),
            PlanChannel.Ios => PaymentProvider.Apple,
            PlanChannel.Android => PaymentProvider.Google,
            _ => PaymentProvider.Stripe
        };
    }

    private static PaymentProvider ResolveWebProvider(IConfiguration configuration)
    {
        var value = configuration["Billing:Payments:WebProvider"];
        if (string.IsNullOrWhiteSpace(value))
        {
            return PaymentProvider.Stripe;
        }

        return Enum.TryParse<PaymentProvider>(value, true, out var provider)
            ? provider
            : PaymentProvider.Stripe;
    }

    private static string? ResolveProviderProductId(
        IConfiguration configuration,
        PlanChannel channel,
        string planKey,
        PlanInterval interval)
    {
        var channelKey = channel.ToString().ToLowerInvariant();
        var intervalKey = interval.ToString().ToLowerInvariant();
        var configKey = $"Billing:Seed:ProviderProductIds:{channelKey}:{planKey}:{intervalKey}";
        var value = configuration[configKey];
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }

        return null;
    }

    private static string? ResolveProviderPriceId(
        IConfiguration configuration,
        PlanChannel channel,
        string planKey,
        PlanInterval interval,
        PaymentProvider provider)
    {
        var channelKey = channel.ToString().ToLowerInvariant();
        var intervalKey = interval.ToString().ToLowerInvariant();
        var configKey = $"Billing:Seed:ProviderPriceIds:{channelKey}:{planKey}:{intervalKey}";
        var value = configuration[configKey];
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }

        if (provider != PaymentProvider.Stripe)
        {
            return null;
        }

        return null;
    }

    private static IReadOnlyList<PlanSeedDefinition> BuildPlanDefinitions(
        string promotionLabel,
        string promotionNote,
        int familyMonthlyAmountCents,
        int familyAnnualAmountCents,
        int familyPlusMonthlyAmountCents,
        int familyPlusAnnualAmountCents,
        int lifetimeAmountCents)
    {
        return
        [
            new PlanSeedDefinition(
                "free",
                "Free",
                PlanType.Subscription,
                TrialDays: 0,
                IsDefault: false,
                Prices:
                [
                    new PlanPriceSeedDefinition(PlanInterval.Free, 0)
                ],
                Promotion: null),
            new PlanSeedDefinition(
                "family",
                "Family",
                PlanType.Subscription,
                TrialDays: 7,
                IsDefault: false,
                Prices:
                [
                    new PlanPriceSeedDefinition(PlanInterval.Monthly, familyMonthlyAmountCents),
                    new PlanPriceSeedDefinition(PlanInterval.Annual, familyAnnualAmountCents)
                ],
                Promotion: null),
            new PlanSeedDefinition(
                "family-plus",
                "Family Plus",
                PlanType.Subscription,
                TrialDays: 7,
                IsDefault: true,
                Prices:
                [
                    new PlanPriceSeedDefinition(PlanInterval.Monthly, familyPlusMonthlyAmountCents),
                    new PlanPriceSeedDefinition(PlanInterval.Annual, familyPlusAnnualAmountCents)
                ],
                Promotion: new PromotionSeedDefinition(promotionLabel, promotionNote)),
            new PlanSeedDefinition(
                "lifetime",
                "Lifetime",
                PlanType.OneTime,
                TrialDays: 0,
                IsDefault: false,
                Prices:
                [
                    new PlanPriceSeedDefinition(PlanInterval.OneTime, lifetimeAmountCents)
                ],
                Promotion: null)
        ];
    }

    private static void ApplyPlanUpdates(Plan plan, PlanSeedDefinition definition)
    {
        if (plan.Type != definition.Type)
        {
            throw new InvalidOperationException(
                $"Plan '{plan.Key}' type mismatch. Expected {definition.Type}, found {plan.Type}.");
        }

        if (plan.DeletedOn is not null)
        {
            plan.Restore();
        }

        if (plan.InactivatedOn is not null)
        {
            plan.Activate();
        }

        if (!string.Equals(plan.DisplayName, definition.DisplayName, StringComparison.Ordinal))
        {
            plan.Rename(definition.DisplayName);
        }

        if (plan.TrialDays != definition.TrialDays)
        {
            plan.SetTrialDays(definition.TrialDays);
        }
    }

    private static void SetDefaultPlan(
        IReadOnlyCollection<Plan> plans,
        IReadOnlyDictionary<string, Plan> planLookup,
        IReadOnlyList<PlanSeedDefinition> definitions)
    {
        var targetDefaultKey = definitions.FirstOrDefault(definition => definition.IsDefault)?.Key;
        if (string.IsNullOrWhiteSpace(targetDefaultKey))
        {
            return;
        }

        if (!planLookup.TryGetValue(targetDefaultKey, out var targetDefault))
        {
            return;
        }

        if (targetDefault.DeletedOn is not null)
        {
            targetDefault.Restore();
        }

        if (targetDefault.InactivatedOn is not null)
        {
            targetDefault.Activate();
        }

        var currentDefault = plans.FirstOrDefault(plan =>
            plan.IsDefault && plan.DeletedOn is null && plan.InactivatedOn is null);
        if (currentDefault?.Id == targetDefault.Id)
        {
            return;
        }

        foreach (var plan in plans.Where(plan => plan.IsDefault && plan.Id != targetDefault.Id))
        {
            plan.MarkDefault(false);
        }

        targetDefault.MarkDefault(true);
        targetDefault.AddEvent(new DefaultPlanChanged(currentDefault?.Id, targetDefault.Id));
    }

    private static void DeactivateMissingPlans(
        IReadOnlyCollection<Plan> plans,
        IReadOnlyList<PlanSeedDefinition> definitions)
    {
        var planKeys = definitions.Select(definition => definition.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var plan in plans)
        {
            if (planKeys.Contains(plan.Key))
            {
                continue;
            }

            if (plan.IsDefault)
            {
                plan.MarkDefault(false);
            }

            if (plan.InactivatedOn is null && plan.DeletedOn is null)
            {
                plan.Deactivate();
            }
        }
    }

    private static void UpsertPlanPrice(
        IModuleDb db,
        List<PlanPrice> existingPrices,
        Plan plan,
        string planKey,
        PlanPriceSeedDefinition definition,
        PlanChannel channel,
        string currency,
        PaymentProvider targetProvider,
        string? providerProductId,
        string? providerPriceId,
        bool allowUpdates,
        DateTimeOffset now)
    {
        var matchingPrices = existingPrices
            .Where(price =>
                price.PlanId == plan.Id &&
                price.Interval == definition.Interval &&
                price.Channel == channel &&
                string.Equals(price.Currency, currency, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var activePrice = matchingPrices.FirstOrDefault(price =>
            price.InactivatedOn is null && price.DeletedOn is null);

        if (activePrice is null)
        {
            var inactiveMatch = allowUpdates
                ? matchingPrices.FirstOrDefault(price =>
                    price.DeletedOn is null &&
                    price.InactivatedOn is not null &&
                    price.Provider == targetProvider &&
                    price.AmountCents == definition.AmountCents)
                : null;

            if (inactiveMatch is not null)
            {
                inactiveMatch.Activate();
                TryUpdateProviderIds(inactiveMatch, targetProvider, providerProductId, providerPriceId);
                return;
            }

            var priceId = CreatePlanPriceId(
                planKey,
                definition.Interval,
                channel,
                currency,
                definition.AmountCents,
                targetProvider,
                startsOn: null,
                endsOn: null);
            var created = PlanPrice.CreateSeeded(
                priceId,
                plan.Id,
                definition.Interval,
                channel,
                currency,
                definition.AmountCents,
                targetProvider,
                providerProductId,
                providerPriceId,
                startsOn: null,
                endsOn: null);
            db.PlanPrices.Add(created);
            existingPrices.Add(created);
            return;
        }

        if (!allowUpdates)
        {
            return;
        }

        var requiresReplacement = activePrice.Provider != targetProvider ||
                                  !string.Equals(activePrice.Currency, currency, StringComparison.OrdinalIgnoreCase) ||
                                  activePrice.AmountCents != definition.AmountCents;

        if (requiresReplacement)
        {
            var replacementStart = activePrice.StartsOn.HasValue && activePrice.StartsOn.Value > now
                ? activePrice.StartsOn.Value
                : now;

            if (activePrice.EndsOn != replacementStart)
            {
                activePrice.UpdateDates(activePrice.StartsOn, replacementStart);
            }

            activePrice.Deactivate();

            var priceId = CreatePlanPriceId(
                planKey,
                definition.Interval,
                channel,
                currency,
                definition.AmountCents,
                targetProvider,
                replacementStart,
                endsOn: null);
            var created = PlanPrice.CreateSeeded(
                priceId,
                plan.Id,
                definition.Interval,
                channel,
                currency,
                definition.AmountCents,
                targetProvider,
                providerProductId,
                providerPriceId,
                replacementStart,
                endsOn: null);
            db.PlanPrices.Add(created);
            existingPrices.Add(created);
            return;
        }

        TryUpdateProviderIds(activePrice, targetProvider, providerProductId, providerPriceId);
    }

    private static void TryUpdateProviderIds(
        PlanPrice price,
        PaymentProvider targetProvider,
        string? providerProductId,
        string? providerPriceId)
    {
        if (targetProvider == PaymentProvider.None)
        {
            return;
        }

        var resolvedProductId = string.IsNullOrWhiteSpace(providerProductId)
            ? price.ProviderProductId
            : providerProductId;
        var resolvedPriceId = string.IsNullOrWhiteSpace(providerPriceId)
            ? price.ProviderPriceId
            : providerPriceId;

        if (string.IsNullOrWhiteSpace(resolvedProductId) && string.IsNullOrWhiteSpace(resolvedPriceId))
        {
            return;
        }

        if (price.ProviderProductId == resolvedProductId &&
            price.ProviderPriceId == resolvedPriceId)
        {
            return;
        }

        price.UpdateProviderIds(resolvedProductId, resolvedPriceId);
    }

    private static void UpsertPromotion(
        IModuleDb db,
        List<Promotion> existingPromotions,
        Plan plan,
        string planKey,
        PlanChannel channel,
        PromotionSeedDefinition definition,
        bool allowUpdates)
    {
        var matchingPromotions = existingPromotions
            .Where(promotion => promotion.PlanId == plan.Id && promotion.Channel == channel)
            .ToList();

        var activePromotion = matchingPromotions.FirstOrDefault(promotion =>
            promotion.InactivatedOn is null && promotion.DeletedOn is null);

        if (activePromotion is null)
        {
            if (allowUpdates)
            {
                var inactivePromotion = matchingPromotions.FirstOrDefault(promotion =>
                    promotion.DeletedOn is null && promotion.InactivatedOn is not null);
                if (inactivePromotion is not null)
                {
                    inactivePromotion.Activate();
                    activePromotion = inactivePromotion;
                }
            }
        }

        if (activePromotion is null)
        {
            var promotionId = CreatePromotionId(planKey, channel, startsOn: null, endsOn: null);
            var created = Promotion.CreateSeeded(
                promotionId,
                plan.Id,
                channel,
                definition.Label,
                definition.Note,
                startsOn: null,
                endsOn: null);
            db.Promotions.Add(created);
            existingPromotions.Add(created);
            return;
        }

        if (!allowUpdates)
        {
            return;
        }

        activePromotion.UpdateCopy(definition.Label, definition.Note);
        activePromotion.UpdateWindow(null, null);
    }

    private static void DeactivateMissingPrices(
        IEnumerable<PlanPrice> prices,
        HashSet<PlanPriceKey> targetKeys)
    {
        foreach (var price in prices)
        {
            if (price.InactivatedOn is not null || price.DeletedOn is not null)
            {
                continue;
            }

            var key = new PlanPriceKey(
                price.PlanId,
                price.Interval,
                price.Channel,
                price.Currency.ToUpperInvariant());

            if (!targetKeys.Contains(key))
            {
                price.Deactivate();
            }
        }
    }

    private static void DeactivateMissingPromotions(
        IEnumerable<Promotion> promotions,
        HashSet<PromotionKey> targetKeys)
    {
        foreach (var promotion in promotions)
        {
            if (promotion.InactivatedOn is not null || promotion.DeletedOn is not null)
            {
                continue;
            }

            var key = new PromotionKey(promotion.PlanId, promotion.Channel);
            if (!targetKeys.Contains(key))
            {
                promotion.Deactivate();
            }
        }
    }

    private sealed record PlanSeedDefinition(
        string Key,
        string DisplayName,
        PlanType Type,
        int TrialDays,
        bool IsDefault,
        IReadOnlyList<PlanPriceSeedDefinition> Prices,
        PromotionSeedDefinition? Promotion);

    private sealed record PlanPriceSeedDefinition(PlanInterval Interval, int AmountCents);

    private sealed record PromotionSeedDefinition(string Label, string Note);

    private sealed record PlanPriceKey(Guid PlanId, PlanInterval Interval, PlanChannel Channel, string Currency);

    private sealed record PromotionKey(Guid PlanId, PlanChannel Channel);

    private static Guid CreatePlanId(string planKey) =>
        CreateDeterministicGuid($"kokenz:billing:plan:{NormalizeKey(planKey)}");

    private static Guid CreatePlanPriceId(
        string planKey,
        PlanInterval interval,
        PlanChannel channel,
        string currency,
        int amountCents,
        PaymentProvider provider,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        var seed = string.Join(
            ":",
            "kokenz",
            "billing",
            "plan-price",
            NormalizeKey(planKey),
            interval.ToString().ToLowerInvariant(),
            channel.ToString().ToLowerInvariant(),
            currency.Trim().ToUpperInvariant(),
            amountCents.ToString(CultureInfo.InvariantCulture),
            provider.ToString().ToLowerInvariant(),
            FormatInstant(startsOn),
            FormatInstant(endsOn));
        return CreateDeterministicGuid(seed);
    }

    private static Guid CreatePromotionId(
        string planKey,
        PlanChannel channel,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        var seed = string.Join(
            ":",
            "kokenz",
            "billing",
            "promotion",
            NormalizeKey(planKey),
            channel.ToString().ToLowerInvariant(),
            FormatInstant(startsOn),
            FormatInstant(endsOn));
        return CreateDeterministicGuid(seed);
    }

    private static Guid CreateDeterministicGuid(string seed)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return new Guid(bytes.AsSpan(0, 16));
    }

    private static string NormalizeKey(string value) => value.Trim().ToLowerInvariant();

    private static string FormatInstant(DateTimeOffset? value) =>
        value.HasValue
            ? value.Value.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)
            : "null";
}
