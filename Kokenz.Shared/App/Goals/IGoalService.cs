using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Goals;

/// <summary>
/// UI-facing service for interacting with goals (create and list).
/// </summary>
/// <remarks>
/// The interface is shared so UI code can remain stable across execution modes (server vs WebAssembly).
/// Implementations may execute in-process on the server or use HTTP to call the Gateway BFF (<c>/api/gateway/*</c>).
/// </remarks>
public interface IGoalService
{
    /// <summary>
    /// Creates a new goal and optionally uploads/attaches an image.
    /// </summary>
    /// <param name="name">The goal name.</param>
    /// <param name="image">Optional image upload payload.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> containing the goal create result.
    /// When an image is supplied, image workflow outcomes are reported via <see cref="GoalCreateResponse.ImageStatus"/> and
    /// <see cref="GoalCreateResponse.ImageError"/> (goal creation may still succeed even if image upload/attach fails).
    /// </returns>
    Task<Result<GoalCreateResponse>> Create(
        string name,
        int tokenCost,
        bool redemptionRequiresApproval,
        GoalImageUpload? image,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the goals visible to the active household context.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A <see cref="Result{T}"/> containing a page model of goals.</returns>
    Task<Result<GoalsPageModel>> Get(CancellationToken cancellationToken = default);
}
