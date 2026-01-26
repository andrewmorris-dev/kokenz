namespace Kokenz.Web.Components.Account.Shared;

public sealed record PlanSelection(
    string PlanKey,
    string OptionId,
    Guid? PriceId,
    string PreferredInterval);
