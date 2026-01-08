namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Represents a change in a custom attribute.
/// </summary>
public record GenericAttributeChange(string Key, object? OldValue, object? NewValue);