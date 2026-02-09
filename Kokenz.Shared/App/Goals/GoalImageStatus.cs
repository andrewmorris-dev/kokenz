namespace Kokenz.Shared.App.Goals;

/// <summary>
/// Indicates the outcome of the optional image workflow during goal creation.
/// </summary>
public enum GoalImageStatus
{
    /// <summary>
    /// No image was supplied.
    /// </summary>
    None = 0,
    /// <summary>
    /// The image was uploaded successfully, but it has not necessarily been attached to the goal.
    /// </summary>
    Uploaded = 1,
    /// <summary>
    /// The image was uploaded and attached to the goal successfully.
    /// </summary>
    Attached = 2,
    /// <summary>
    /// The image workflow failed (upload and/or attach).
    /// </summary>
    Failed = 3
}
