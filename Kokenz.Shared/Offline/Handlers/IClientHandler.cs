using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Offline.Handlers;

public interface IClientHandler<in TRequest, TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
