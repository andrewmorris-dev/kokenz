using System.Globalization;

namespace Kokenz.Web.Client.Models.Pricing;

public static class PricingPlanCatalog
{
    private static readonly CultureInfo UsCulture = CultureInfo.GetCultureInfo("en-US");

    private static readonly IReadOnlyList<PricingPlanDefinition> Definitions =
    [
        new PricingPlanDefinition(
            "tab_free",
            "free",
            "Free",
            "Basic",
            "Free for one-child homes",
            "Free",
            "No credit card. Upgrade later if you need more.",
            true,
            [
                new PricingOptionDefinition("free", "free", "Free", "$0", "Free")
            ],
            [
                new PricingFeatureViewModel("1 household + 1 child profile", true),
                new PricingFeatureViewModel("Create chores with token values", true),
                new PricingFeatureViewModel("Create goals + request redemptions", true),
                new PricingFeatureViewModel("Parent approve/reject redemptions", true),
                new PricingFeatureViewModel("Ledger-based balance (audit trail)", true),
                new PricingFeatureViewModel("Premium templates (not included)", false)
            ]),
        new PricingPlanDefinition(
            "tab_family",
            "family",
            "Family",
            "Standard",
            "Family Plan",
            "Family",
            "Flexible for growing households.",
            true,
            [
                new PricingOptionDefinition("monthly", "monthly", "Monthly", "TBD", "Per month"),
                new PricingOptionDefinition("annual", "annual", "Annual", "TBD", "Billed annually")
            ],
            [
                new PricingFeatureViewModel("Everything in Free", true),
                new PricingFeatureViewModel("Multiple child profiles", true),
                new PricingFeatureViewModel("Recurring chores / routines", true),
                new PricingFeatureViewModel("Co-parenting / multiple adults", true),
                new PricingFeatureViewModel("Longer history", true),
                new PricingFeatureViewModel("Premium templates (5 included, add-ons available)", true),
                new PricingFeatureViewModel("AI Assistant", false)
            ]),
        new PricingPlanDefinition(
            "tab_family_plus",
            "family-plus",
            "Family Plus",
            "Premium",
            "Family Plus",
            "Family Plus",
            "Advanced routines + AI support.",
            true,
            [
                new PricingOptionDefinition("monthly", "monthly", "Monthly", "TBD", "Per month"),
                new PricingOptionDefinition("annual", "annual", "Annual", "TBD", "Billed annually")
            ],
            [
                new PricingFeatureViewModel("Everything in Family", true),
                new PricingFeatureViewModel("AI Assistant (fair-use limits apply)", true),
                new PricingFeatureViewModel("Advanced routines", true),
                new PricingFeatureViewModel("Extended history + monthly summaries", true),
                new PricingFeatureViewModel("Premium templates (10 included, add-ons available)", true),
                new PricingFeatureViewModel("Expanded caregiver roles + permissions", true)
            ]),
        new PricingPlanDefinition(
            "tab_founders",
            "lifetime",
            "Founders",
            "Limited",
            "Founders Lifetime",
            "Founders",
            "Limited-time lifetime upgrade. Details will be shared with subscribers.",
            true,
            [
                new PricingOptionDefinition("one_time", "onetime", "One-time", "TBD", "One-time")
            ],
            [
                new PricingFeatureViewModel("Everything in Family Plus", true),
                new PricingFeatureViewModel("Lifetime access to core premium features", true),
                new PricingFeatureViewModel("Priority updates", true),
                new PricingFeatureViewModel("Founders badge + perks", true),
                new PricingFeatureViewModel("Direct feedback channel", true),
                new PricingFeatureViewModel("No kid-facing commercialization", true)
            ])
    ];

    private static readonly IReadOnlyList<PricingPlanViewModel> DefaultPlans = BuildInternal(null);

    public static IReadOnlyList<PricingPlanViewModel> Build(PricingPageModel? data)
        => data is null ? DefaultPlans : BuildInternal(data);

    private static IReadOnlyList<PricingPlanViewModel> BuildInternal(PricingPageModel? data)
    {
        var planLookup = data?.Plans.ToDictionary(plan => plan.Key, StringComparer.OrdinalIgnoreCase) ??
                         new Dictionary<string, PricingPlanModel>(StringComparer.OrdinalIgnoreCase);

        var plans = new List<PricingPlanViewModel>(Definitions.Count);

        foreach (var definition in Definitions)
        {
            planLookup.TryGetValue(definition.Key, out var planData);
            plans.Add(BuildPlan(definition, planData));
        }

        return plans;
    }

    private static PricingPlanViewModel BuildPlan(PricingPlanDefinition definition, PricingPlanModel? planData)
    {
        var pricingOptions = new List<PricingOptionViewModel>(definition.PricingOptions.Count);
        var hasPlanData = planData is not null;

        foreach (var option in definition.PricingOptions)
        {
            var price = FindPrice(planData, option.IntervalKey);
            if (hasPlanData && price is null)
            {
                continue;
            }

            string priceLabel;
            if (price is null)
            {
                priceLabel = option.DefaultPrice;
            }
            else if (option.IntervalKey.Equals("annual", StringComparison.OrdinalIgnoreCase))
            {
                priceLabel = FormatMonthlyEquivalent(price.Currency, price.AmountCents);
            }
            else
            {
                priceLabel = FormatPrice(price.Currency, price.AmountCents);
            }

            pricingOptions.Add(new PricingOptionViewModel(
                option.Id,
                option.Label,
                priceLabel,
                option.PriceSuffix,
                price?.Id));
        }

        var isVisible = definition.IsVisible && (!hasPlanData || pricingOptions.Count > 0);

        return new PricingPlanViewModel(
            definition.Id,
            definition.Key,
            planData?.Id,
            definition.Name,
            definition.OfferLabel,
            definition.Heading,
            definition.Badge,
            definition.OfferNote,
            isVisible,
            pricingOptions,
            definition.Features);
    }

    private static PricingPlanPriceModel? FindPrice(PricingPlanModel? planData, string intervalKey)
    {
        if (planData?.Prices is not { Count: > 0 })
        {
            return null;
        }

        return planData.Prices.FirstOrDefault(price =>
            string.Equals(price.Interval, intervalKey, StringComparison.OrdinalIgnoreCase));
    }

    private static string FormatPrice(string currency, int amountCents)
        => FormatPrice(currency, amountCents / 100m, forceTwoDecimals: false);

    private static string FormatPrice(string currency, decimal amount, bool forceTwoDecimals)
    {
        var format = forceTwoDecimals ? "0.00" : "0.##";

        if (string.Equals(currency, "USD", StringComparison.OrdinalIgnoreCase))
        {
            return $"${amount.ToString(format, UsCulture)}";
        }

        var suffix = string.IsNullOrWhiteSpace(currency)
            ? string.Empty
            : $" {currency.ToUpperInvariant()}";

        return amount.ToString(format, CultureInfo.InvariantCulture) + suffix;
    }

    private static string FormatMonthlyEquivalent(string currency, int annualAmountCents)
    {
        var monthly = Math.Round(annualAmountCents / 1200m, 2, MidpointRounding.AwayFromZero);
        return FormatPrice(currency, monthly, forceTwoDecimals: true);
    }

    private sealed record PricingPlanDefinition(
        string Id,
        string Key,
        string Name,
        string OfferLabel,
        string Heading,
        string Badge,
        string OfferNote,
        bool IsVisible,
        IReadOnlyList<PricingOptionDefinition> PricingOptions,
        IReadOnlyList<PricingFeatureViewModel> Features);

    private sealed record PricingOptionDefinition(
        string Id,
        string IntervalKey,
        string Label,
        string DefaultPrice,
        string PriceSuffix);
}
