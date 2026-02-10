using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Goals;

/// <summary>
/// Defines the shared request/response contract for creating a planning goal.
/// </summary>
/// <remarks>
/// This contract is implemented by the Planning module and is invoked in typical app flows via the Gateway BFF.
/// </remarks>
public class CreateGoal
{
    /// <summary>
    /// Request to create a new goal.
    /// </summary>
    /// <param name="Name">
    /// The goal name. Must not be blank. The handler trims surrounding whitespace and enforces the domain maximum length.
    /// </param>
    /// <remarks>
    /// When executed in-process via <c>HandlerInvoker</c>, this request requires the parent profile and active account policies.
    /// </remarks>
    public record Request(
        string Name,
        int TokenCost = 0,
        bool RedemptionRequiresApproval = true) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="Id">The id of the newly created goal.</param>
    public record Response(Guid Id);
}
