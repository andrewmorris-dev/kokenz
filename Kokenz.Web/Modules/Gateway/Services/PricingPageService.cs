using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Pricing;
using Kokenz.Web.Client.Services;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class PricingPageService(PricingCatalogService pricingCatalogService) : IPricingPageService
{
    public async Task<Result<PricingPageModel>> Get(string? channel = null, CancellationToken cancellationToken = default)
    {
        var plansResult = await pricingCatalogService.GetPlans(channel, cancellationToken, "Failed to load pricing.");
        if (!plansResult.IsSuccess || plansResult.Value is null)
        {
            return Result<PricingPageModel>.Failure(plansResult.Problem!);
        }

        return Result<PricingPageModel>.Success(new PricingPageModel(plansResult.Value));
    }
}
