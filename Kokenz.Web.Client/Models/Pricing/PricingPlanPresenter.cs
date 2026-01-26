using Kokenz.Web.Client.Models.Home;

namespace Kokenz.Web.Client.Models.Pricing;

public static class PricingPlanPresenter
{
    public static IReadOnlyList<PricingPlanViewModel> ForPricing(PricingPageModel? data)
        => PricingPlanCatalog.Build(data);

    public static IReadOnlyList<PricingPlanViewModel> ForHome(HomePageModel? data)
    {
        if (data is null)
        {
            return PricingPlanCatalog.Build(null);
        }

        var pricingData = new PricingPageModel(data.PricingPlans);
        return PricingPlanCatalog.Build(pricingData);
    }
}
