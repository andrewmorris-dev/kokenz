using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Platform.Core.Data.Seeder;

/// <summary>
/// Options for a specific <see cref="ISeeder"/> implementation.
/// </summary>
/// <typeparam name="TSeeder">The seeder type these options apply to.</typeparam>
public class SeederOptions<TSeeder>
{
    /// <summary>
    /// Gets the seeder type this option instance targets.
    /// </summary>
    public static Type SeederType => typeof(TSeeder);

    /// <summary>
    /// Gets or sets when the seeder should execute.
    /// </summary>
    public RunMode RunMode { get; set; } = RunMode.RunOnFirstLoadOnly;

    /// <summary>
    /// Gets or sets the environments that are allowed to run this seeder.
    /// </summary>
    /// <remarks>Defaults to Development, Staging, and Production. An empty list allows all environments.</remarks>
    public string[] AllowedEnvironments { get; set; } = [
        Environments.Development,
        Environments.Staging,
        Environments.Production
    ];
}
