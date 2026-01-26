using Kokenz.Shared.Services;
using Telerik.Blazor.Components;

namespace Kokenz.Test.Helpers;

public sealed class NoopNotificationService : INotificationService
{
    public void Attach(TelerikNotification notification)
    {
    }

    public void ShowError(string message)
    {
    }

    public void ShowSuccess(string message)
    {
    }

    public void ShowWarning(string message)
    {
    }
}
