using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kokenz.Web.Platform.Core.Module;

/// <summary>
/// Provides extension methods for registering and configuring Kokenz modules and endpoint registrars within an ASP.NET
/// Core application.
/// </summary>
/// <remarks>The Extensions class contains methods intended to be called from the application's Program.cs file to
/// integrate Kokenz modules into the application's dependency injection and request pipeline. These methods enable
/// modular composition by discovering and registering implementations of IModule and IEndpointRegistrar from
/// application dependencies. This approach allows modules to participate in both the application's build and
/// configuration phases, supporting extensibility and separation of concerns.</remarks>
public static class Extensions
{
    /// <summary>
    /// Adds Kokenz modules, endpoint registrars, and related services to the specified WebApplicationBuilder for
    /// modular application composition.
    /// </summary>
    /// <remarks>This method scans application dependencies for types implementing IModule and
    /// IEndpointRegistrar, registers them as singletons, and invokes their Build methods to allow modules to
    /// participate in application setup. Call this method early in the application's startup configuration to ensure
    /// all modules are properly registered and initialized.</remarks>
    /// <param name="builder">The WebApplicationBuilder to which Kokenz modules and services will be added. Cannot be null.</param>
    /// <returns>The same WebApplicationBuilder instance, configured with Kokenz modules and services.</returns>
    public static WebApplicationBuilder AddKokenz(this WebApplicationBuilder builder, Type? hostModuleType = null, params Type[] excludedModuleTypes)
    {
        builder.Services.AddKokenz(builder.Configuration);

        // Discover endpoint registrars through Scrutor so modules can contribute HTTP endpoints.
        builder.Services.Scan(scan => scan
            .FromApplicationDependencies(assembly => assembly.GetName().Name?.StartsWith(nameof(Kokenz)) == true)
            .AddClasses(classes => classes.AssignableTo(typeof(IEndpointRegistrar)))
            .As<IEndpointRegistrar>()
            .WithSingletonLifetime());

        // Discover modules via Scrutor and register them as singletons so they can participate in Build/Configure.
        builder.Services.Scan(scan => scan
            .FromApplicationDependencies(assembly => assembly.GetName().Name?.StartsWith(nameof(Kokenz)) == true)
            .AddClasses(classes => classes.AssignableTo<IModule>())
            .As<IModule>()
            .WithSingletonLifetime());

        var modules = new List<IModule>();

        // Build a temporary provider so DI can instantiate modules before the real host is built.
        // Disposes it immediately but keeps the instances so Build/Configure run on the same objects.
        using (var provider = builder.Services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        }))
        {
            modules.AddRange(provider.GetServices<IModule>());
        }

        if (excludedModuleTypes is { Length: > 0 })
        {
            modules = modules
                .Where(module => !excludedModuleTypes.Any(excluded => excluded.IsAssignableFrom(module.GetType())))
                .ToList();
        }

        var orderedModules = modules.ToList();
        if (hostModuleType is not null)
        {
            var hostModules = orderedModules
                .Where(m => hostModuleType.IsAssignableFrom(m.GetType()))
                .ToList();

            if (hostModules.Count == 0)
            {
                var exact = orderedModules.FirstOrDefault(m => m.GetType() == hostModuleType);
                if (exact is not null)
                {
                    hostModules.Add(exact);
                }
            }

            foreach (var module in hostModules)
            {
                orderedModules.Remove(module);
                orderedModules.Add(module);
            }
        }
        else
        {
            var applicationAssembly = builder.Environment.ApplicationName;
            var hostModules = orderedModules
                .Where(m => string.Equals(m.GetType().Assembly.GetName().Name, applicationAssembly, StringComparison.Ordinal))
                .ToList();

            foreach (var module in hostModules)
            {
                orderedModules.Remove(module);
                orderedModules.Add(module);
            }
        }

        foreach (var module in orderedModules)
        {
            module.Build(builder);
        }

        builder.Services.RemoveAll<IModule>();

        foreach (var module in orderedModules)
        {
            builder.Services.AddSingleton(module);
        }

        builder.Services.AddKokenzHandlers();

        return builder;
    }

    /// <summary>
    /// Configures the application by invoking all registered modules and mapping endpoints using registered endpoint
    /// registrars.
    /// </summary>
    /// <remarks>This method discovers and executes all services implementing <see cref="IModule"/> and <see
    /// cref="IEndpointRegistrar"/> from the application's dependency injection container. Each module's configuration
    /// and endpoint mapping logic will be applied in the order they are registered.</remarks>
    /// <param name="app">The <see cref="WebApplication"/> instance to configure. Cannot be null.</param>
    /// <returns>The same <see cref="WebApplication"/> instance, enabling method chaining.</returns>
    public static WebApplication UseKokenz(this WebApplication app)
    {
        app.Services.EnqueueSeeders();
        
        // Allow each module to run its Configure step
        foreach (var module in app.Services.GetServices<IModule>())
        {
            module.Configure(app);
        }

        // Allow registered endpoint registrars to map HTTP endpoints.
        foreach (var registrar in app.Services.GetServices<IEndpointRegistrar>())
        {
            registrar.MapEndpoints(app);
        }
        
        return app;
    }

    /// <summary>
    /// Enqueues all registered seeders for execution if a seed job queue is available.
    /// </summary>
    /// <param name="services">The application's root service provider.</param>
    public static void EnqueueSeeders(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        var seederTypes = scopedProvider.GetServices<ISeeder>()
            .Select(seeder => seeder.GetType())
            .Distinct()
            .ToList();

        var queue = scopedProvider.GetService<ISeedJobQueue>();
        if (queue is null)
        {
            return;
        }

        foreach (var type in seederTypes)
        {
            queue.TryEnqueue(type, async (serviceProvider, cancellationToken) =>
            {
                var seeder = (ISeeder)serviceProvider.GetRequiredService(type);
                await seeder.Execute(serviceProvider, cancellationToken);
            });
        }

        queue.Complete();
    }

    /// <summary>
    /// Executes all registered seeders sequentially within the current process.
    /// </summary>
    /// <param name="services">The application's root service provider.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public static async Task RunSeedersAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        var seederTypes = scopedProvider.GetServices<ISeeder>()
            .Select(seeder => seeder.GetType())
            .Distinct()
            .ToList();

        var loggerFactory = scopedProvider.GetService<ILoggerFactory>();
        var seedingLogger = loggerFactory?.CreateLogger("Kokenz.Module.Seeding");
        var verboseSeedLogging = string.Equals(
            Environment.GetEnvironmentVariable("Kokenz_SEED_LOG_VERBOSE"),
            "1",
            StringComparison.OrdinalIgnoreCase);

        foreach (var type in seederTypes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (verboseSeedLogging)
            {
                Console.WriteLine($"[Kokenz.Module.Seeding] Running seeder {type.FullName}");
            }

            seedingLogger?.LogInformation("Running seeder {SeederType}", type.FullName);

            using var seederScope = services.CreateScope();
            var provider = seederScope.ServiceProvider;
            var seeder = (ISeeder)provider.GetRequiredService(type);
            await seeder.Execute(provider, cancellationToken);

            seedingLogger?.LogInformation("Seeder {SeederType} completed", type.FullName);

            if (verboseSeedLogging)
            {
                Console.WriteLine($"[Kokenz.Module.Seeding] Seeder {type.FullName} completed");
            }
        }
    }

    /// <summary>
    /// Registers all interfaces implemented by the specified DbContext type that derive from IKokenzDb as scoped
    /// services in the dependency injection container.
    /// </summary>
    /// <remarks>Each interface derived from IKokenzDb that is implemented by the specified DbContext type is
    /// registered as a scoped service, resolving to the same DbContext instance. This ensures that all such interfaces
    /// share the same context and change tracking within a request scope.</remarks>
    /// <param name="services">The IServiceCollection to add the service registrations to.</param>
    /// <param name="dbContextType">The type of the DbContext whose IKokenzDb-derived interfaces will be registered. Must implement one or more
    /// interfaces that derive from IKokenzDb.</param>
    /// <returns>The IServiceCollection instance with the added service registrations. This enables method chaining.</returns>
    public static IServiceCollection AddModuleDbInterfaces(this IServiceCollection services, Type dbContextType)
    {
        var dbContextInterfaces = dbContextType.GetInterfaces()
            .Where(i => typeof(IKokenzDb).IsAssignableFrom(i))
            //.Where(i => typeof(IKokenzDb).IsAssignableFrom(i) || i == typeof(ISagaDb) || i == typeof(IQueueDb))
            .ToList();

        foreach (var dbContextInterface in dbContextInterfaces)
        {
            // resolve module interfaces to the same DbContext instance that was registered
            // via AddDbContext so that all changes are tracked by a single context
            services.TryAdd(new ServiceDescriptor(
                dbContextInterface,
                sp => sp.GetRequiredService(dbContextType),
                ServiceLifetime.Scoped));
        }

        return services;
    }
}
