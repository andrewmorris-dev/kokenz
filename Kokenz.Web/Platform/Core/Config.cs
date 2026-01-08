using FluentValidation;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;

namespace Kokenz.Web.Platform.Core;

/// <summary>
/// Provides extension methods for registering core Kokenz services with the dependency injection container.
/// </summary>
public static class Config
{
    /// <param name="services">The service collection to which the Kokenz services will be added. Cannot be null.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds Kokenz handler pipeline services and decorators to the specified service collection.
        /// </summary>
        /// <remarks>This method registers the default handler pipeline decorators and invoker required for
        /// Kokenz. Decorators are added in the order of execution, similar to ASP.NET Core middleware.</remarks>
        /// <param name="configuration">The application configuration used to configure Kokenz services. Cannot be null.</param>
        /// <returns>The same instance of <see cref="IServiceCollection"/> that was provided, to support method chaining.</returns>
        public void AddKokenz(IConfiguration configuration)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<IHandlerContextAccessor, HandlerContextAccessor>();

            // Default decorators for handler pipeline. Place in order of execution, same way as .NET Core middleware does.
            services.AddScoped<IHandlerDecorator, HandlerContextDecorator>();
            services.AddScoped<IHandlerDecorator, ValidationDecorator>();
            services.AddScoped<IHandlerDecorator, LoggingDecorator>();

            services.AddScoped<HandlerInvoker>();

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
        public void AddKokenzHandlers()
        {
            services.Scan(scan => scan
                .FromApplicationDependencies(assembly => assembly.GetName().Name?.StartsWith(nameof(Kokenz)) == true)
                .AddClasses(classes => classes.AssignableTo(typeof(IHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
                .AddClasses(classes => classes.AssignableTo(typeof(IHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());
        }
    }
}