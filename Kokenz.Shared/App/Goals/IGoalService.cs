using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Goals;

public interface IGoalService
{
    Task<Result<GoalCreateResponse>> Create(
        string name,
        GoalImageUpload? image,
        CancellationToken cancellationToken = default);

    Task<Result<GoalsPageModel>> Get(CancellationToken cancellationToken = default);
}

