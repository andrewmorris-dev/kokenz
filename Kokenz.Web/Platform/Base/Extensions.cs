using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Provides helpers for reading display metadata from Prefab enumerations.
/// </summary>
public static partial class Extensions
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Gets the localized display name for the enum value.
    /// </summary>
    public static string GetName(this Enum enumValue) => enumValue.GetDisplayValue(attr => attr.GetName() ?? string.Empty);

    /// <summary>
    /// Gets the localized short name for the enum value.
    /// </summary>
    public static string GetShortName(this Enum enumValue) => enumValue.GetDisplayValue(attr => attr.GetShortName() ?? string.Empty);

    /// <summary>
    /// Gets the localized description for the enum value.
    /// </summary>
    public static string GetDescription(this Enum enumValue) => enumValue.GetDisplayValue(attr => attr.GetDescription() ?? string.Empty);

    /// <summary>
    /// Gets the localized group label for the enum value.
    /// </summary>
    public static string GetGroup(this Enum enumValue) => enumValue.GetDisplayValue(attr => attr.GetGroupName() ?? string.Empty);

    /// <summary>
    /// Gets the display order assigned to the enum value.
    /// </summary>
    public static int GetOrder(this Enum enumValue)
    {
        var member = enumValue.GetType().GetMember(enumValue.ToString()).FirstOrDefault();
        if (member is null)
        {
            return 0;
        }

        var attribute = member.GetCustomAttribute<DisplayAttribute>();
        return attribute?.GetOrder() ?? 0;
    }

    private static string GetDisplayValue(this Enum enumValue, Func<DisplayAttribute, string> valueSelector)
    {
        var member = enumValue.GetType().GetMember(enumValue.ToString()).FirstOrDefault();
        if (member is null)
        {
            return enumValue.ToString();
        }

        var attribute = member.GetCustomAttribute<DisplayAttribute>();
        if (attribute is null)
        {
            return enumValue.ToString();
        }

        var value = valueSelector(attribute);
        return string.IsNullOrWhiteSpace(value) ? enumValue.ToString() : value;
    }

    public static string ToSnakeCase(string value)
    {
        var text = value.Trim();
        text = WhitespaceRegex().Replace(text, "_");
        return text.ToLower(CultureInfo.InvariantCulture);
    }
}
