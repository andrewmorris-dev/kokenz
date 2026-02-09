using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Represents a household (a group of profiles) owned by a user.
/// </summary>
public sealed class Household : EntityWithAuditAndStatus<Guid>
{
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Creates a new household with an optional display name.
    /// </summary>
    public static Household Create(Guid ownerUserId, string? name = null)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new ArgumentException("Owner user id is required.", nameof(ownerUserId));
        }

        return new Household
        {
            Id = Guid.CreateVersion7(),
            OwnerUserId = ownerUserId,
            Name = NormalizeName(name)
        };
    }

    /// <summary>
    /// Renames the household.
    /// </summary>
    public void Rename(string name)
    {
        Name = NormalizeName(name);
    }

    private static string NormalizeName(string? name)
    {
        var trimmed = string.IsNullOrWhiteSpace(name) ? "Household" : name.Trim();
        if (trimmed.Length > Rules.NameMaxLength)
        {
            throw new ArgumentException($"Household name cannot exceed {Rules.NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }

    /// <summary>
    /// Validation limits for household fields.
    /// </summary>
    public static class Rules
    {
        public const int NameMaxLength = 80;
    }
}
