namespace Kokenz.Web.Platform.Core.Domain.Exceptions;

/// <summary>
/// Root of all domain‐rule violations.
/// </summary>
public class DomainException(string message) : Exception(message);