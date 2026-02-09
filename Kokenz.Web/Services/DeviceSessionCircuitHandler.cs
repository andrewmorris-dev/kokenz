using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Kokenz.Web.Services;

// Captures the device-session token for Blazor Server circuits where IHttpContextAccessor may be unavailable.
internal sealed class DeviceSessionCircuitHandler(
    IDeviceSessionTokenResolver tokenResolver,
    IDeviceSessionTokenAccessor tokenAccessor) : CircuitHandler
{
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var token = tokenResolver.ResolveToken();
        if (!string.IsNullOrWhiteSpace(token))
        {
            tokenAccessor.Token = token;
        }

        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        tokenAccessor.Token = null;
        return Task.CompletedTask;
    }
}

