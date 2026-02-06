using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Shared.Offline.Handlers;

public sealed class ClientHandlerInvoker(IServiceProvider services)
{
    public async Task<TResponse> Execute<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
    {
        var validator = services.GetService<IValidator<TRequest>>();
        if (validator is not null)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);
        }

        var handler = services.GetRequiredService<IClientHandler<TRequest, TResponse>>();
        return await handler.HandleAsync(request, cancellationToken);
    }
}
