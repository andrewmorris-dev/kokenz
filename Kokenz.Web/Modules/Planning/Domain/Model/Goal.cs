using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Model;

public class Goal : EntityWithAuditAndStatus<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public Guid? ImageAssetId { get; private set; }

    public static Goal Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Goal name is required.", nameof(name));
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > Rules.NameMaxLength)
        {
            throw new ArgumentException($"Goal name cannot exceed {Rules.NameMaxLength} characters.", nameof(name));
        }

        var goal = new Goal
        {
            Id = Guid.CreateVersion7(),
            Name = trimmedName
        };
        
        goal.AddEvent(new GoalCreated(goal.Id, goal.Name));
        
        return goal;
    }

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

    public static class Rules
    {
        public const int NameMaxLength = 100;
    }
}
