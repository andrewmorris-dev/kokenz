using FluentValidation;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Platform.Core.Outbox;

namespace Kokenz.Web.Platform.Core;

/// <summary>
/// Provides extension methods for registering core Kokenz services with the dependency injection container.
/// </summary>
public static class Config
{
    /// <param name="services">The service collection to which the Kokenz services will be added. Cannot be null.</param>
    /// <summary>
    /// Adds Kokenz handler pipeline services and decorators to the specified service collection.
    /// </summary>
    /// <remarks>This method registers the default handler pipeline decorators and invoker required for
    /// Kokenz. Decorators are added in the order of execution, similar to ASP.NET Core middleware.</remarks>
    /// <param name="configuration">The application configuration used to configure Kokenz services. Cannot be null.</param>
    /// <returns>The same instance of <see cref="IServiceCollection"/> that was provided, to support method chaining.</returns>
    public static void AddKokenz(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IHandlerContextAccessor, HandlerContextAccessor>();

        // Default decorators for handler pipeline. Place in order of execution, same way as .NET Core middleware does.
        services.AddScoped<IHandlerDecorator, HandlerContextDecorator>();
        services.AddScoped<IHandlerDecorator, ValidationDecorator>();
        services.AddScoped<IHandlerDecorator, LoggingDecorator>();

        services.AddScoped<HandlerInvoker>();

        services.AddScoped<IEventDispatcher, EventDispatcher>();
        services.AddSingleton<IEventRegistry, EventRegistry>();
        services.AddScoped<IOutboxQueue, OutboxQueue>();
        services.AddScoped<OutboxRetentionProcessor>();

        services.AddOptions<EventDispatcherOptions>()
            .Bind(configuration.GetSection("Outbox:Dispatcher"));

        services.AddOptions<OutboxEventRegistryOptions>()
            .Bind(configuration.GetSection("Outbox:Registry"));

        services.AddOptions<OutboxWorkerOptions>()
            .Bind(configuration.GetSection("Outbox"))
            .Validate(o => o.WorkerCount > 0, "Outbox worker count must be greater than 0.")
            .Validate(o => o.BatchSize > 0, "Outbox batch size must be greater than 0.")
            .Validate(o => o.LockSeconds > 0, "Outbox lock duration must be greater than 0.")
            .Validate(o => o.MaxAttempts > 0, "Outbox max attempts must be greater than 0.");

        services.AddOptions<OutboxRetentionOptions>()
            .Bind(configuration.GetSection("Outbox:Retention"))
            .Validate(o => o.BatchSize > 0, "Outbox retention batch size must be greater than 0.")
            .Validate(o => o.MaxBatchesPerRun > 0, "Outbox retention max batches per run must be greater than 0.")
            .Validate(o => o.PollMinutes > 0, "Outbox retention poll minutes must be greater than 0.")
            .Validate(o => o.ProcessedRetentionDays >= 0, "Outbox retention processed retention days must be greater than or equal to 0.")
            .Validate(o => o.DeadRetentionDays >= 0, "Outbox retention dead retention days must be greater than or equal to 0.");

        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<OutboxRetentionWorker>();

        services.Scan(scan => scan
            .FromApplicationDependencies(assembly => assembly.GetName().Name?.StartsWith(nameof(Kokenz)) == true)
            .AddClasses(classes => classes.AssignableTo(typeof(IValidator<>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());
    }

    /// <summary>
    /// Scans Kokenz assemblies for handler implementations and registers them with the dependency injection container.
    /// </summary>
    /// <remarks>Call this after all Kokenz modules are loaded so Scrutor can discover handlers defined within them.</remarks>
    public static void AddKokenzHandlers(this IServiceCollection services)
    {
        services.Scan(scan => scan
            .FromApplicationDependencies(assembly => assembly.GetName().Name?.StartsWith(nameof(Kokenz)) == true)
            .AddClasses(classes => classes.AssignableTo(typeof(IHandler<,>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IHandler<>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IEventHandler<>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());
    }
}
