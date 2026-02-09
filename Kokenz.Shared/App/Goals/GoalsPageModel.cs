namespace Kokenz.Shared.App.Goals;

/// <summary>
/// UI model for rendering a goals list.
/// </summary>
/// <param name="Goals">The goal summaries to display.</param>
public sealed record GoalsPageModel(IReadOnlyList<GoalSummaryModel> Goals);
