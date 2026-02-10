using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Planning.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Planning).ToLower();
    
    DbSet<Goal> Goals { get; }
    DbSet<ChoreAssignment> ChoreAssignments { get; }
    DbSet<ChoreOccurrence> ChoreOccurrences { get; }
}
