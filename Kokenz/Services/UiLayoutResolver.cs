using Kokenz.Shared.Services;

namespace Kokenz.Services;

public sealed class UiLayoutResolver : IUiLayoutResolver
{
    public Type WebLayout => typeof(Kokenz.Shared.Layout.MainLayout);
    public Type AppLayout => typeof(Kokenz.Shared.Layout.AppKitLayout);
}
