namespace Kokenz.Web.Platform.Core.Data.Seeder;

/// <summary>
/// Indicates when a data loader should be run.
/// </summary>
public enum RunMode
{
    /// <summary>
    /// Data loader will be run only for a newly-initialized database
    /// </summary>
    RunOnFirstLoadOnly,
    /// <summary>
    /// Data loader will be run once only in a given database
    /// </summary>
    SingleRun,
    /// <summary>
    /// Data loader will run every time the app starts up
    /// </summary>
    RunAlways
}

