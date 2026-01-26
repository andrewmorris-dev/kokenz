using Kokenz.Shared.Services;

namespace Kokenz.Web.Client.Services;

public sealed class UiLayoutResolver : IUiLayoutResolver
{
    public Type WebLayout => typeof(Kokenz.Web.Client.Layout.MainLayout);
    public Type AppLayout => typeof(Kokenz.Web.Client.Layout.MainLayout);
}
