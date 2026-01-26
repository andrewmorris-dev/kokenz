using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Home;

namespace Kokenz.Web.Client.Services;

public interface IHomePageService
{
    Task<Result<HomePageModel>> Get(string? channel = null, CancellationToken cancellationToken = default);
}
