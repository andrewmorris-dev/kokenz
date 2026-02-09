using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

public enum HouseholdMemberRole
{
    Owner = 0,
    Member = 1
}

public sealed class HouseholdMember : EntityWithAudit<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid UserId { get; private set; }
    public HouseholdMemberRole Role { get; private set; }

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

