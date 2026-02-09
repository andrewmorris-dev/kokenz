using System;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.Profiles;

/// <summary>
/// UI-facing service for selecting/locking the active profile for the current device session (cookie/header),
/// including parent-PIN verification and reset flows.
/// </summary>
public interface IProfileSessionService
{
    Task<Result<SelectProfileResult>> SelectProfileAsync(
        Guid profileId,
        string? pin = null,
        CancellationToken cancellationToken = default);

    Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default);

    Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(
        string email,
        string token,
        string newPin,
        CancellationToken cancellationToken = default);
}
