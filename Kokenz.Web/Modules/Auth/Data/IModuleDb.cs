using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Data;

/// <summary>
/// Auth module database contract for read-write operations.
/// </summary>
public interface IModuleDb : IKokenzDb
{
    /// <summary>
    /// Database schema name used by the Auth module.
    /// </summary>
    static string SchemaName => "auth";

    /// <summary>
    /// Households owned by users.
    /// </summary>
    DbSet<Household> Households { get; }
    /// <summary>
    /// Membership links between users and households.
    /// </summary>
    DbSet<HouseholdMember> HouseholdMembers { get; }
    /// <summary>
    /// Device sessions used to track active profile selection and verification state.
    /// </summary>
    DbSet<DeviceSession> DeviceSessions { get; }
    /// <summary>
    /// Profiles within a household (parent/child).
    /// </summary>
    DbSet<Profile> Profiles { get; }
    /// <summary>
    /// Signup intent records used to track and correlate signup flows.
    /// </summary>
    DbSet<SignupIntent> SignupIntents { get; }
    /// <summary>
    /// Account access state (for example active vs suspended).
    /// </summary>
    DbSet<AccountAccess> AccountAccesses { get; }
}
