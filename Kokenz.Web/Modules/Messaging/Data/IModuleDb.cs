using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Messaging.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Messaging).ToLower();

    DbSet<MessagingMessage> MessagingMessages { get; }
}
