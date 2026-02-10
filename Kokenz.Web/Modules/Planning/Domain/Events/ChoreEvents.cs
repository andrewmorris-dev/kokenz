using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Events;

/// <summary>
/// Domain event raised when a chore occurrence is approved (including auto-approval for trust-based chores).
/// </summary>
public sealed record ChoreOccurrenceApproved(
    Guid OccurrenceId,
    Guid HouseholdId,
    Guid ChildProfileId,
    Guid ActorProfileId,
    string ChoreName,
    int TokenAmount,
    DateTimeOffset ApprovedOnUtc) : Event;

