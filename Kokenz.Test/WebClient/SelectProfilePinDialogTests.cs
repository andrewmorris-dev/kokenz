using Bunit;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.Components.Profiles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.WebClient;

public sealed class SelectProfilePinDialogTests : WebClientTestContext
{
    [Fact]
    public void ResetFlowRequestsAndConfirmsPinThenCloses()
    {
        var profileId = Guid.NewGuid();
        var session = new CapturingProfileSessionService();
        Services.AddScoped<IProfileSessionService>(_ => session);

        var closed = false;

        var cut = RenderWithAuth<SelectProfilePinDialog>(parameters => parameters
            .Add(p => p.IsOpen, true)
            .Add(p => p.ProfileId, profileId)
            .Add(p => p.ProfileName, "Parent")
            .Add(p => p.ReturnUrl, "/pricing")
            .Add(p => p.SelectionPath, "/profiles")
            .Add(p => p.Pin, "")
            .Add(p => p.PinChanged, EventCallback.Factory.Create<string>(this, _ => { }))
            .Add(p => p.OnClose, EventCallback.Factory.Create(this, () => closed = true)));

        cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Forgot PIN?", StringComparison.OrdinalIgnoreCase))
            .Click();

        cut.Find("input[type='email']").Change("parent@kokenz.local");
        cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Send reset code", StringComparison.OrdinalIgnoreCase))
            .Click();

        session.RequestedEmail.ShouldBe("parent@kokenz.local");
        cut.WaitForAssertion(() =>
            cut.Markup.ShouldContain("Reset code sent"));

        cut.Find("input[placeholder=\"Enter the code from your email\"]").Change("token-123");
        cut.Find("input[placeholder=\"4 or 6 digits\"]").Change("1234");
        cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Reset PIN", StringComparison.OrdinalIgnoreCase))
            .Click();

        session.ConfirmedEmail.ShouldBe("parent@kokenz.local");
        session.ConfirmedToken.ShouldBe("token-123");
        session.ConfirmedNewPin.ShouldBe("1234");
        closed.ShouldBeTrue();
    }

    private sealed class CapturingProfileSessionService : IProfileSessionService
    {
        public string? RequestedEmail { get; private set; }
        public string? ConfirmedEmail { get; private set; }
        public string? ConfirmedToken { get; private set; }
        public string? ConfirmedNewPin { get; private set; }

        public Task<Result<SelectProfileResult>> SelectProfileAsync(
            Guid profileId,
            string? pin = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<SelectProfileResult>.Failure(new ResultProblem(
                "Not used.",
                "Not used.",
                500,
                Code: "not_used")));

        public Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Result<LockProfileResult>.Success(new LockProfileResult()));

        public Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            RequestedEmail = email;
            return Task.FromResult(Result<ParentPinResetRequestedResult>.Success(new ParentPinResetRequestedResult()));
        }

        public Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(
            string email,
            string token,
            string newPin,
            CancellationToken cancellationToken = default)
        {
            ConfirmedEmail = email;
            ConfirmedToken = token;
            ConfirmedNewPin = newPin;
            return Task.FromResult(Result<ParentPinResetConfirmedResult>.Success(new ParentPinResetConfirmedResult(ProfileId: Guid.NewGuid())));
        }
    }
}
