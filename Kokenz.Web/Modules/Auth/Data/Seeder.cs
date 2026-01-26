using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Shared.Auth.Signup;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Data;

public sealed class Seeder : KokenzDbSeeder<Seeder, IModuleDb>
{
    public const string SeedEmail = "dev@kokenz.local";
    public const string SeedPassword = "Kokenz123!";
    public const string SeedDisplayName = "Kokenz Dev";
    public const string SeedProfileName = "Parent";
    public const string SeedPin = "1234";

    protected override Task ApplyViews(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected override async Task SeedData(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var pinHasher = serviceProvider.GetRequiredService<IPasswordHasher<UserProfile>>();

        var user = await userManager.FindByEmailAsync(SeedEmail);
        if (user is null)
        {
            user = new AppUser
            {
                Id = Guid.CreateVersion7(),
                UserName = SeedEmail,
                Email = SeedEmail,
                EmailConfirmed = true,
                DisplayName = SeedDisplayName
            };

            var result = await userManager.CreateAsync(user, SeedPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Seed user creation failed: {errors}");
            }
        }
        else if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await userManager.UpdateAsync(user);
        }

        if (!await userManager.HasPasswordAsync(user))
        {
            var result = await userManager.AddPasswordAsync(user, SeedPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Seed user password set failed: {errors}");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var access = await db.AccountAccesses
            .FirstOrDefaultAsync(candidate => candidate.UserId == user.Id, cancellationToken);
        var accessChanged = false;

        if (access is null)
        {
            access = AccountAccess.Create(user.Id, AccountAccessStatus.Active, "seed", null, now);
            db.AccountAccesses.Add(access);
            accessChanged = true;
        }
        else if (access.Status != AccountAccessStatus.Active)
        {
            access.SetStatus(AccountAccessStatus.Active, "seed", null, now);
            accessChanged = true;
        }

        var profile = await db.Profiles
            .FirstOrDefaultAsync(candidate =>
                candidate.UserId == user.Id &&
                candidate.Type == ProfileType.Parent &&
                candidate.DeletedOn == null,
                cancellationToken);

        if (profile is null)
        {
            profile = UserProfile.CreateParent(user.Id, SeedProfileName);
            var hash = pinHasher.HashPassword(profile, SeedPin);
            profile.SetPinHash(hash, now);
            db.Profiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var profileChanged = false;
        if (string.IsNullOrWhiteSpace(profile.PinHash))
        {
            var hash = pinHasher.HashPassword(profile, SeedPin);
            profile.SetPinHash(hash, now);
            profileChanged = true;
        }

        if (accessChanged || profileChanged)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
