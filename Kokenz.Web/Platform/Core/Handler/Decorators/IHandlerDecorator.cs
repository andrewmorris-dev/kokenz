namespace Kokenz.Web.Platform.Core.Handler.Decorators;

/// <summary>
/// Defines a contract for decorating handler execution with additional behavior, such as logging, validation, or
/// exception handling.
/// </summary>
/// <remarks>Implementations of this interface can be used to add cross-cutting concerns around handler invocation
/// in a pipeline. Decorators can inspect or modify the request, context, or response, and may perform actions before or
/// after calling the next handler in the chain. This interface is typically used in scenarios where handler logic needs
/// to be extended without modifying the original handler implementation.</remarks>
public interface IHandlerDecorator
{
    Task<TResponse> Invoke<TRequest, TResponse>(Func<TRequest, CancellationToken, Task<TResponse>> next,
        TRequest request, CancellationToken cancellationToken);
}