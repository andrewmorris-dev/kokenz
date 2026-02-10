using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Model;

/// <summary>
/// Represents a planning goal.
/// </summary>
/// <remarks>
/// This aggregate enforces goal invariants and raises domain events consumed by the application layer to publish
/// outbox integration events.
/// </remarks>
public class Goal : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid CreatedByProfileId { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public Guid? ImageAssetId { get; private set; }

    /// <summary>
    /// Token cost required to redeem this goal.
    /// </summary>
    /// <remarks>
    /// A cost of <c>0</c> allows a goal to be redeemed for free.
    /// </remarks>
    public int TokenCost { get; private set; }

    /// <summary>
    /// Whether this goal requires parent approval before it can be redeemed.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c> for new goals.
    /// </remarks>
    public bool RedemptionRequiresApproval { get; private set; } = true;

    /// <summary>
    /// Creates a new <see cref="Goal"/> with the provided name.
    /// </summary>
    /// <param name="name">The goal name. Must not be blank and must not exceed <see cref="Rules.NameMaxLength"/>.</param>
    /// <param name="householdId">The household that owns this goal.</param>
    /// <param name="createdByProfileId">The profile that created this goal.</param>
    /// <returns>A newly created goal instance.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is blank or exceeds the maximum length.</exception>
    /// <remarks>
    /// Raises a <c>GoalCreated</c> domain event.
    /// </remarks>
    public static Goal Create(
        string name,
        int tokenCost,
        bool redemptionRequiresApproval,
        Guid householdId,
        Guid createdByProfileId)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (createdByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Created by profile id is required.", nameof(createdByProfileId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Goal name is required.", nameof(name));
        }

        if (tokenCost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokenCost), "Token cost cannot be negative.");
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > Rules.NameMaxLength)
        {
            throw new ArgumentException($"Goal name cannot exceed {Rules.NameMaxLength} characters.", nameof(name));
        }

        var goal = new Goal
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            CreatedByProfileId = createdByProfileId,
            Name = trimmedName,
            TokenCost = tokenCost,
            RedemptionRequiresApproval = redemptionRequiresApproval
        };
        
        goal.AddEvent(new GoalCreated(goal.Id, goal.Name));
        
        return goal;
    }

    /// <summary>
    /// Attaches an image asset to the goal.
    /// </summary>
    /// <param name="assetId">The media asset id to associate with the goal.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="assetId"/> is empty.</exception>
    /// <remarks>
    /// No-ops when the supplied asset id matches the current <see cref="ImageAssetId"/>.
    /// When the image changes, raises a <c>GoalImageAttached</c> domain event that includes the previous asset id.
    /// </remarks>
    public void AttachImage(Guid assetId)
    {
        if (assetId == Guid.Empty)
        {
            throw new ArgumentException("Image asset id is required.", nameof(assetId));
        }

        if (ImageAssetId == assetId)
        {
            return;
        }

        var previous = ImageAssetId;
        ImageAssetId = assetId;

        AddEvent(new GoalImageAttached(Id, assetId, previous));
    }

    /// <summary>
    /// Domain rules for goals.
    /// </summary>
    public static class Rules
    {
        public const int NameMaxLength = 100;
    }
}
