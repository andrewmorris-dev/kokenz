using Kokenz.Web.Client.Services;
using Xunit;

namespace Kokenz.Test.WebClient;

public class FormFactorTests
{
    [Fact]
    public void ReturnsWebAssemblyFormFactor()
    {
        var formFactor = new FormFactor();

        formFactor.GetFormFactor().ShouldBe("WebAssembly");
    }

    [Fact]
    public void ReturnsCurrentPlatform()
    {
        var formFactor = new FormFactor();

        formFactor.GetPlatform().ShouldBe(Environment.OSVersion.ToString());
    }
}
