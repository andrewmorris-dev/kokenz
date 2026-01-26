using Kokenz.Web.Client.Models.Pricing;

namespace Kokenz.Web.Client.Models.Home;

public sealed record HomePageModel(IReadOnlyList<PricingPlanModel> PricingPlans);
