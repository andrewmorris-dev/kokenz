using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Model;

public class Goal : EntityWithAuditAndStatus<Guid>
{
    public string Name { get; private set; } = string.Empty;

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

    public static class Rules
    {
        public const int NameMaxLength = 100;
    }
}
