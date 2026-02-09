using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Role of a user within a household.
/// </summary>
public enum HouseholdMemberRole
{
    /// <summary>
    /// Household owner.
    /// </summary>
    Owner = 0,
    /// <summary>
    /// Non-owner member.
    /// </summary>
    Member = 1
}

/// <summary>
/// Represents membership of a user in a household.
/// </summary>
public sealed class HouseholdMember : EntityWithAudit<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid UserId { get; private set; }
    public HouseholdMemberRole Role { get; private set; }

    /// <summary>
    /// Creates a new household membership link.
    /// </summary>
    public static HouseholdMember Create(Guid householdId, Guid userId, HouseholdMemberRole role)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        return new HouseholdMember
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            UserId = userId,
            Role = role
        };
    }
}
