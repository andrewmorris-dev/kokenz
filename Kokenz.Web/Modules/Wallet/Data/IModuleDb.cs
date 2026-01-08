using Kokenz.Web.Platform.Core.Data;

namespace Kokenz.Web.Modules.Wallet.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Wallet).ToLower();
}