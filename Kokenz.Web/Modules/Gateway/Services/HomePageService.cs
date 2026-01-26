using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Home;
using Kokenz.Web.Client.Services;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class HomePageService(PricingCatalogService pricingCatalogService) : IHomePageService
{
    public async Task<Result<HomePageModel>> Get(string? channel = null, CancellationToken cancellationToken = default)
    {
        var plansResult = await pricingCatalogService.GetPlans(channel, cancellationToken, "Failed to load pricing.");
        if (!plansResult.IsSuccess || plansResult.Value is null)
        {
            return Result<HomePageModel>.Failure(plansResult.Problem!);
        }

        return Result<HomePageModel>.Success(new HomePageModel(plansResult.Value));
    }
}
