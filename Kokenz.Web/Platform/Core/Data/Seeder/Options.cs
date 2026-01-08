namespace Kokenz.Web.Platform.Core.Data.Seeder;

/// <summary>
/// Options for a specific <see cref="ISeeder"/> implementation.
/// </summary>
/// <typeparam name="TSeeder">The seeder type these options apply to.</typeparam>
public class SeederOptions<TSeeder>
{
    /// <summary>
    /// Gets or sets when the seeder should execute.
    /// </summary>
    public RunMode RunMode { get; set; } = RunMode.RunOnFirstLoadOnly;
}