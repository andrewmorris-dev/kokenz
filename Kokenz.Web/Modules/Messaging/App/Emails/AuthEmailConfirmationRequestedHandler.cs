using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Platform.Core.Eventing;
using AuthEmailConfirmationRequested = Kokenz.Web.Shared.Auth.Users.Events.EmailConfirmationRequested;

namespace Kokenz.Web.Modules.Messaging.App.Emails;

public sealed class AuthEmailConfirmationRequestedHandler(EmailDispatchService dispatchService)
    : IEventHandler<AuthEmailConfirmationRequested>
{
    public Task Handle(AuthEmailConfirmationRequested @event, CancellationToken cancellationToken)
        => dispatchService.SendEmailConfirmationAsync(
            @event,
            @event.Email,
            @event.ConfirmationUrl,
            cancellationToken);
}
