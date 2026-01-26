using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Shared.Auth.Profiles.Events;

namespace Kokenz.Web.Modules.Messaging.App.Emails;

public sealed class ParentPinResetCompletedHandler(EmailDispatchService dispatchService)
    : IEventHandler<ParentPinResetCompleted>
{
    public Task Handle(ParentPinResetCompleted @event, CancellationToken cancellationToken)
        => dispatchService.SendParentPinResetCompletedAsync(@event, @event.Email, cancellationToken);
}
