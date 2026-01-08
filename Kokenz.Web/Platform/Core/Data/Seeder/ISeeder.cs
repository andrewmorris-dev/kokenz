namespace Kokenz.Web.Platform.Core.Data.Seeder;

/// <summary>
/// Represents a seeder that can be used to seed the database with data.
/// </summary>
public interface ISeeder
{
    /// <summary>
    /// Executes the seed task.
    /// </summary>
    Task Execute(IServiceProvider serviceProvider, CancellationToken cancellationToken);
}