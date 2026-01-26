namespace Kokenz.Shared.Services;

public interface IUiLayoutResolver
{
    Type WebLayout { get; }
    Type AppLayout { get; }
}
