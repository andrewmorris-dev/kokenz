namespace Kokenz.Web.Platform.Core.Endpoints;

/// <summary>
/// Allows modules to map their own exception types into a stable RFC7807 ProblemDetails shape.
/// </summary>
public interface IExceptionProblemMapper
{
    bool TryMap(Exception exception, out ProblemDescriptor problem);
}

