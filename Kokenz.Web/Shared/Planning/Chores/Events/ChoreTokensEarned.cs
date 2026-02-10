using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Planning.Chores.Events;

/// <summary>
/// Outbox integration event published when a child earns tokens from an approved chore occurrence.
/// </summary>
/// <remarks>
/// This event is enqueued by the Planning module and consumed by the Wallet module to credit the child's token balance.
/// </remarks>
[OutboxEvent("planning.chores.tokens-earned")]
public sealed record ChoreTokensEarned(
    Guid HouseholdId,
    Guid ChildProfileId,
    Guid ActorProfileId,
    Guid OccurrenceId,
    string ChoreName,
    int TokenAmount,
    DateTimeOffset OccurredOnUtc) : IOutboxEvent;

