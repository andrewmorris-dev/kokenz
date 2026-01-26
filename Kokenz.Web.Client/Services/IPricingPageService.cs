using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Pricing;

namespace Kokenz.Web.Client.Services;

public interface IPricingPageService
{
    Task<Result<PricingPageModel>> Get(string? channel = null, CancellationToken cancellationToken = default);
}
