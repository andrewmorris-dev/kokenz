using FluentValidation;
using FluentValidation.Results;

namespace Kokenz.Web.Platform.Core.Handler.Decorators;

/// <summary>
/// Decorator that runs all registered FluentValidation validators for the current request type
/// before the handler executes.
/// </summary>
/// <remarks>
/// Validators are resolved on demand per request, allowing pages and modules to register request-specific
/// validators without touching handler implementations. When no validators are registered, the decorator
/// simply forwards execution to the next component in the pipeline.
/// </remarks>
public sealed class ValidationDecorator(IServiceProvider serviceProvider) : IHandlerDecorator
{
    public async Task<TResponse> Invoke<TRequest, TResponse>(
        Func<TRequest, CancellationToken, Task<TResponse>> next,
        TRequest request,
        CancellationToken cancellationToken)
    {
        var failures = await ValidateAsync(request, cancellationToken);

        if (failures.Count != 0)
        {
            throw new ValidationException(failures);
        }

        return await next(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyCollection<ValidationFailure>> ValidateAsync<TRequest>(
        TRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return [];
        }

        var validators = serviceProvider.GetServices<IValidator<TRequest>>();

        var enumerable = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (enumerable.Length == 0)
        {
            return [];
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = new List<ValidationFailure>();

        foreach (var validator in enumerable)
        {
            var result = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);

            if (!result.IsValid)
            {
                failures.AddRange(result.Errors.Where(f => f is not null));
            }
        }

        return failures;
    }
}
