using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Auth.Profiles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Kokenz.Test.Integration.Modules.Auth;

[Collection("Seeder")]
public sealed class OwnerProvisioningDefaultsTests
{
    private readonly TestFixture _fixture;

    public OwnerProvisioningDefaultsTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateParentProfileCreatesHouseholdWithDefaultNameWhenMissing()
    {
        var userId = Guid.NewGuid();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId.ToString("D"));

        using (var scope = _fixture.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var existing = await userManager.FindByIdAsync(userId.ToString("D"));
            existing.ShouldBeNull();

            var email = $"owner-{userId:N}@kokenz.local";
            var user = new AppUser
            {
                Id = userId,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = "Owner"
            };

            var create = await userManager.CreateAsync(user);
            create.Succeeded.ShouldBeTrue(create.Errors.FirstOrDefault()?.Description);
        }

        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/parent",
            new CreateParentProfile.Request(ProfileProvisioningDefaults.DefaultOwnerProfileName));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<CreateParentProfile.Response>();
        payload.ShouldNotBeNull();

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var household = await db.Households
                .IgnoreQueryFilters()
                .SingleAsync(candidate => candidate.OwnerUserId == userId && candidate.DeletedOn == null);

            household.Name.ShouldBe(ProfileProvisioningDefaults.DefaultHouseholdName);

            var hasOwnerMembership = await db.HouseholdMembers.AnyAsync(candidate =>
                candidate.HouseholdId == household.Id
                && candidate.UserId == userId
                && candidate.Role == HouseholdMemberRole.Owner);
            hasOwnerMembership.ShouldBeTrue();

            var profile = await db.Profiles
                .IgnoreQueryFilters()
                .SingleAsync(candidate => candidate.Id == payload!.ProfileId);

            profile.HouseholdId.ShouldBe(household.Id);
            profile.Type.ShouldBe(ProfileType.Parent);
            profile.DisplayName.ShouldBe(ProfileProvisioningDefaults.DefaultOwnerProfileName);
            profile.PinHash.ShouldBeNullOrWhiteSpace();
            profile.RequiresPin.ShouldBeFalse();
        }
    }
}
