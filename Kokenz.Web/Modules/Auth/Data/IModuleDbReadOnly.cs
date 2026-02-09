using Kokenz.Web.Platform.Core.Data;

namespace Kokenz.Web.Modules.Auth.Data;

/// <summary>
/// Auth module database contract for read-only operations.
/// </summary>
public interface IModuleDbReadOnly : IModuleDb, IKokenzDbReadOnly
{
}
