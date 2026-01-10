namespace Kokenz.Web.Modules.Media.Options;

public sealed class MediaCleanupOptions
{
    public const string SectionName = "Media:Cleanup";

    public bool Enabled { get; init; } = true;
    public int UnattachedRetentionDays { get; init; } = 3;
    public int BatchSize { get; init; } = 500;
    public int MaxBatchesPerRun { get; init; } = 10;
    public int RunAtHourLocal { get; init; } = 23;
    public int RunAtMinuteLocal { get; init; } = 0;
}
