using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Media.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Media).ToLower();

    DbSet<MediaAsset> MediaAssets { get; }
}
