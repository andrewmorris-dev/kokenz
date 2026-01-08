namespace Kokenz.Web.Shared.Planning.Goals;

public class CreateGoal
{
    public record Request(string Name);

    public record Response(Guid Id);
}