using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Platform.Core.Eventing;
using AuthPasswordResetLinkRequested = Kokenz.Web.Shared.Auth.Users.Events.PasswordResetLinkRequested;

namespace Kokenz.Web.Modules.Messaging.App.Emails;

public sealed class AuthPasswordResetLinkRequestedHandler(EmailDispatchService dispatchService)
    : IEventHandler<AuthPasswordResetLinkRequested>
{
    public Task Handle(AuthPasswordResetLinkRequested @event, CancellationToken cancellationToken)
        => dispatchService.SendPasswordResetLinkAsync(
            @event,
            @event.Email,
            @event.ResetUrl,
            cancellationToken);
}
