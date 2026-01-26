using Telerik.Blazor;
using Telerik.Blazor.Components;

namespace Kokenz.Shared.Services;

public interface INotificationService
{
    void Attach(TelerikNotification notification);
    void ShowError(string message);
    void ShowSuccess(string message);
    void ShowWarning(string message);
}

public sealed class NotificationService : INotificationService
{
    private readonly Queue<NotificationModel> _pending = new();
    private TelerikNotification? _notification;

    public void Attach(TelerikNotification notification)
    {
        _notification = notification ?? throw new ArgumentNullException(nameof(notification));
        FlushPending();
    }

    public void ShowError(string message) =>
        Show(message, ThemeConstants.Notification.ThemeColor.Error);

    public void ShowSuccess(string message) =>
        Show(message, ThemeConstants.Notification.ThemeColor.Success);

    public void ShowWarning(string message) =>
        Show(message, ThemeConstants.Notification.ThemeColor.Warning);

    private void Show(string message, string themeColor)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var model = new NotificationModel
        {
            Text = message,
            ThemeColor = themeColor,
            CloseAfter = 3000
        };

        if (_notification is { } notification)
        {
            notification.Show(model);
            return;
        }

        _pending.Enqueue(model);
    }

    private void FlushPending()
    {
        if (_notification is not { } notification)
        {
            return;
        }

        while (_pending.Count > 0)
        {
            notification.Show(_pending.Dequeue());
        }
    }
}
