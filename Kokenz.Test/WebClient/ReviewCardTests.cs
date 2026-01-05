using Bunit;
using Kokenz.Web.Client.Components.Base;
using Xunit;

namespace Kokenz.Test.WebClient;

public class ReviewCardTests : BunitContext
{
    [Fact]
    public void RendersStarIconsFromRating()
    {
        var cut = Render<ReviewCard>(parameters => parameters
            .Add(p => p.FullStars, 4)
            .Add(p => p.HasHalfStar, true)
            .Add(p => p.Name, "Reviewer")
            .Add(p => p.Role, "Tester")
            .Add(p => p.Text, "Text"));

        cut.FindAll(".bi-star-fill").Count.ShouldBe(4);
        cut.FindAll(".bi-star-half").ShouldHaveSingleItem();
    }
}
