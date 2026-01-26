using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Platform.Core.Eventing;
using AuthWelcomeEmailRequested = Kokenz.Web.Shared.Auth.Users.Events.WelcomeEmailRequested;

namespace Kokenz.Web.Modules.Messaging.App.Emails;

public sealed class AuthWelcomeEmailRequestedHandler(EmailDispatchService dispatchService)
    : IEventHandler<AuthWelcomeEmailRequested>
{
    public Task Handle(AuthWelcomeEmailRequested @event, CancellationToken cancellationToken)
        => dispatchService.SendWelcomeEmailAsync(@event, @event.Email, cancellationToken);
}
