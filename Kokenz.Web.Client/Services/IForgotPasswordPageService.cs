using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;

namespace Kokenz.Web.Client.Services;

public interface IForgotPasswordPageService
{
    Task<Result<ForgotPasswordResponse>> SendAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default);
}
