namespace Kokenz.Web.Platform.Core.Domain.Exceptions;

/// <summary>
/// Thrown when a concurrency conflict is detected.
/// </summary>
public class ConcurrencyException : DomainException
{
    public ConcurrencyException() : base("The record you attempted to modify was changed by another process.") { }
}
