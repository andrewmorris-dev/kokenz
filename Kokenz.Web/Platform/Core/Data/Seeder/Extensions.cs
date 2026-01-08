namespace Kokenz.Web.Platform.Core.Data.Seeder;

public static class Extensions
{
    /// <summary>
    /// Registers a seeder and its options so it can participate in environment-aware execution.
    /// </summary>
    /// <typeparam name="TSeeder">Seeder implementation.</typeparam>
    /// <param name="services">The host service collection.</param>
    /// <param name="runMode">Determines when the seeder is allowed to run.</param>
    /// <param name="allowedEnvironments">The environments that are allowed to run this seeder.</param>
    /// <returns>The provided service collection.</returns>
    public static IServiceCollection AddSeeder<TSeeder>(
        this IServiceCollection services,
        RunMode runMode = RunMode.RunOnFirstLoadOnly,
        params string[] allowedEnvironments)
        where TSeeder : class, ISeeder
    {
        services.AddScoped<ISeeder, TSeeder>();
        services.AddScoped<TSeeder>();
        services.Configure<SeederOptions<TSeeder>>(opts =>
        {
            opts.RunMode = runMode;
            if (allowedEnvironments.Length > 0)
            {
                opts.AllowedEnvironments = allowedEnvironments;
            }
        });

        return services;
    }
}

/// <summary>
/// Allows hosts to enqueue seed jobs that a background service will execute.
/// </summary>
public interface ISeedJobQueue
{
    /// <summary>
    /// Attempts to enqueue a seed job for the specified seeder type.
    /// </summary>
    /// <param name="seederType">The concrete <see cref="ISeeder"/> type to execute.</param>
    /// <param name="job">The delegate that performs the seed work.</param>
    /// <returns><c>true</c> if the job was queued; otherwise <c>false</c>.</returns>
    bool TryEnqueue(Type seederType, Func<IServiceProvider, CancellationToken, Task> job);

    /// <summary>
    /// Marks the queue as complete, signalling no further jobs will be enqueued.
    /// </summary>
    void Complete();
}
