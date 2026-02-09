namespace Kokenz.Shared.App.Goals;

public sealed record GoalImageUpload(string FileName, string ContentType, Stream Content, long Length);

