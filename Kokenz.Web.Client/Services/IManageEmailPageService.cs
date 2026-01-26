using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Account;

namespace Kokenz.Web.Client.Services;

public interface IManageEmailPageService
{
    Task<Result<ManageEmailResponse>> SendVerificationAsync(
        string email,
        string? baseUrl,
        CancellationToken cancellationToken = default);

    Task<Result<ManageEmailResponse>> SendChangeAsync(
        string newEmail,
        string? baseUrl,
        CancellationToken cancellationToken = default);
}
