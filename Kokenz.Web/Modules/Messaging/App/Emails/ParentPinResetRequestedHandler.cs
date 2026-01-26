using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Shared.Auth.Profiles.Events;

namespace Kokenz.Web.Modules.Messaging.App.Emails;

public sealed class ParentPinResetRequestedHandler(EmailDispatchService dispatchService)
    : IEventHandler<ParentPinResetRequested>
{
    public Task Handle(ParentPinResetRequested @event, CancellationToken cancellationToken)
        => dispatchService.SendParentPinResetAsync(@event, @event.Email, @event.ResetToken, cancellationToken);
}
