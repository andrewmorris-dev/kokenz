using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;

namespace Kokenz.Web.Client.Services;

public interface IResendEmailConfirmationPageService
{
    Task<Result<ResendEmailConfirmationResponse>> SendAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default);
}
