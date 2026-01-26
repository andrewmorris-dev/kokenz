using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => "auth";

    DbSet<UserProfile> Profiles { get; }
    DbSet<SignupIntent> SignupIntents { get; }
    DbSet<AccountAccess> AccountAccesses { get; }
}
