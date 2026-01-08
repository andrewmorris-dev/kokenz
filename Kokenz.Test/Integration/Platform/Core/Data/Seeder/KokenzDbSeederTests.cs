using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Integration.Platform.Core.Data.Seeder;

[Collection("Seeder")]
public sealed class KokenzDbSeederTests
{
    private readonly TestFixture _fixture;

    public KokenzDbSeederTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RunAlwaysSeedsEveryTime()
    {
        await CleanupAsync(RunAlwaysSeeder.SeederName, RunAlwaysSeeder.KeyGroup);
        RunAlwaysSeeder.Reset();

        var options = new SeederOptions<RunAlwaysSeeder>
        {
            RunMode = RunMode.RunAlways,
            AllowedEnvironments = [Environments.Development]
        };

        await ExecuteSeederAsync<RunAlwaysSeeder>(options);
        await ExecuteSeederAsync<RunAlwaysSeeder>(options);

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var logCount = await db.SeederLogs.CountAsync(x => x.SeederName == RunAlwaysSeeder.SeederName);
        logCount.ShouldBe(2);

        var runModes = await db.SeederLogs
            .Where(x => x.SeederName == RunAlwaysSeeder.SeederName)
            .Select(x => x.RunMode)
            .ToListAsync();
        runModes.ShouldAllBe(x => x == RunMode.RunAlways.ToString());

        var dataCount = await db.GenericAttributes.CountAsync(x => x.KeyGroup == RunAlwaysSeeder.KeyGroup);
        dataCount.ShouldBe(2);

        RunAlwaysSeeder.ApplyViewsCalls.ShouldBe(2);
        RunAlwaysSeeder.SeedDataCalls.ShouldBe(2);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SingleRunSkipsSecondExecutionButStillAppliesViews()
    {
        await CleanupAsync(SingleRunSeeder.SeederName, SingleRunSeeder.KeyGroup);

        var options = new SeederOptions<SingleRunSeeder>
        {
            RunMode = RunMode.SingleRun,
            AllowedEnvironments = [Environments.Development]
        };

        SingleRunSeeder.Reset();
        await ExecuteSeederAsync<SingleRunSeeder>(options);

        SingleRunSeeder.Reset();
        await ExecuteSeederAsync<SingleRunSeeder>(options);

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var logCount = await db.SeederLogs.CountAsync(x => x.SeederName == SingleRunSeeder.SeederName);
        logCount.ShouldBe(1);

        var dataCount = await db.GenericAttributes.CountAsync(x => x.KeyGroup == SingleRunSeeder.KeyGroup);
        dataCount.ShouldBe(1);

        SingleRunSeeder.ApplyViewsCalls.ShouldBe(1);
        SingleRunSeeder.SeedDataCalls.ShouldBe(0);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RunOnFirstLoadOnlySkipsSecondExecutionButStillAppliesViews()
    {
        await CleanupAsync(FirstLoadSeeder.SeederName, FirstLoadSeeder.KeyGroup);

        var options = new SeederOptions<FirstLoadSeeder>
        {
            RunMode = RunMode.RunOnFirstLoadOnly,
            AllowedEnvironments = [Environments.Development]
        };

        FirstLoadSeeder.Reset();
        await ExecuteSeederAsync<FirstLoadSeeder>(options);

        FirstLoadSeeder.Reset();
        await ExecuteSeederAsync<FirstLoadSeeder>(options);

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var logCount = await db.SeederLogs.CountAsync(x => x.SeederName == FirstLoadSeeder.SeederName);
        logCount.ShouldBe(1);

        var dataCount = await db.GenericAttributes.CountAsync(x => x.KeyGroup == FirstLoadSeeder.KeyGroup);
        dataCount.ShouldBe(1);

        FirstLoadSeeder.ApplyViewsCalls.ShouldBe(1);
        FirstLoadSeeder.SeedDataCalls.ShouldBe(0);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SkipsWhenEnvironmentNotAllowed()
    {
        await CleanupAsync(EnvironmentRestrictedSeeder.SeederName, EnvironmentRestrictedSeeder.KeyGroup);
        EnvironmentRestrictedSeeder.Reset();

        var options = new SeederOptions<EnvironmentRestrictedSeeder>
        {
            RunMode = RunMode.RunAlways,
            AllowedEnvironments = ["Nope"]
        };

        await ExecuteSeederAsync<EnvironmentRestrictedSeeder>(options);

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var logCount = await db.SeederLogs.CountAsync(x => x.SeederName == EnvironmentRestrictedSeeder.SeederName);
        logCount.ShouldBe(0);

        var dataCount = await db.GenericAttributes.CountAsync(x => x.KeyGroup == EnvironmentRestrictedSeeder.KeyGroup);
        dataCount.ShouldBe(0);

        EnvironmentRestrictedSeeder.ApplyViewsCalls.ShouldBe(0);
        EnvironmentRestrictedSeeder.SeedDataCalls.ShouldBe(0);
    }

    private async Task ExecuteSeederAsync<TSeeder>(SeederOptions<TSeeder> options)
        where TSeeder : class, ISeeder
    {
        using var scope = _fixture.Services.CreateScope();
        var provider = scope.ServiceProvider;

        var overrides = new Dictionary<Type, object>
        {
            [typeof(IOptions<SeederOptions<TSeeder>>)] = Options.Create(options)
        };
        var overrideProvider = new OverrideServiceProvider(provider, overrides);

        var seeder = ActivatorUtilities.CreateInstance<TSeeder>(provider);
        await seeder.Execute(overrideProvider, CancellationToken.None);
    }

    private async Task CleanupAsync(string seederName, string keyGroup)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var logs = await db.SeederLogs
            .Where(x => x.SeederName == seederName)
            .ToListAsync();
        if (logs.Count > 0)
        {
            db.SeederLogs.RemoveRange(logs);
        }

        var attributes = await db.GenericAttributes
            .IgnoreQueryFilters()
            .Where(x => x.KeyGroup == keyGroup)
            .ToListAsync();
        if (attributes.Count > 0)
        {
            db.GenericAttributes.RemoveRange(attributes);
        }

        await db.SaveChangesAsync();
    }

    private sealed class OverrideServiceProvider(IServiceProvider baseProvider, IReadOnlyDictionary<Type, object> overrides)
        : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            if (overrides.TryGetValue(serviceType, out var service))
            {
                return service;
            }

            return baseProvider.GetService(serviceType);
        }
    }

    private sealed class RunAlwaysSeeder : KokenzDbSeeder<RunAlwaysSeeder, AppDb>
    {
        public const string KeyGroup = "Test.Seeder.RunAlways";
        public static string SeederName => typeof(RunAlwaysSeeder).FullName ?? nameof(RunAlwaysSeeder);
        public static int ApplyViewsCalls { get; private set; }
        public static int SeedDataCalls { get; private set; }

        public static void Reset()
        {
            ApplyViewsCalls = 0;
            SeedDataCalls = 0;
        }

        protected override Task ApplyViews(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            ApplyViewsCalls++;
            return Task.CompletedTask;
        }

        protected override Task SeedData(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            SeedDataCalls++;
            db.GenericAttributes.Add(BuildAttribute(KeyGroup));
            return Task.CompletedTask;
        }
    }

    private sealed class SingleRunSeeder : KokenzDbSeeder<SingleRunSeeder, AppDb>
    {
        public const string KeyGroup = "Test.Seeder.SingleRun";
        public static string SeederName => typeof(SingleRunSeeder).FullName ?? nameof(SingleRunSeeder);
        public static int ApplyViewsCalls { get; private set; }
        public static int SeedDataCalls { get; private set; }

        public static void Reset()
        {
            ApplyViewsCalls = 0;
            SeedDataCalls = 0;
        }

        protected override Task ApplyViews(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            ApplyViewsCalls++;
            return Task.CompletedTask;
        }

        protected override Task SeedData(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            SeedDataCalls++;
            db.GenericAttributes.Add(BuildAttribute(KeyGroup));
            return Task.CompletedTask;
        }
    }

    private sealed class EnvironmentRestrictedSeeder : KokenzDbSeeder<EnvironmentRestrictedSeeder, AppDb>
    {
        public const string KeyGroup = "Test.Seeder.EnvRestricted";
        public static string SeederName => typeof(EnvironmentRestrictedSeeder).FullName ?? nameof(EnvironmentRestrictedSeeder);
        public static int ApplyViewsCalls { get; private set; }
        public static int SeedDataCalls { get; private set; }

        public static void Reset()
        {
            ApplyViewsCalls = 0;
            SeedDataCalls = 0;
        }

        protected override Task ApplyViews(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            ApplyViewsCalls++;
            return Task.CompletedTask;
        }

        protected override Task SeedData(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            SeedDataCalls++;
            db.GenericAttributes.Add(BuildAttribute(KeyGroup));
            return Task.CompletedTask;
        }
    }

    private sealed class FirstLoadSeeder : KokenzDbSeeder<FirstLoadSeeder, AppDb>
    {
        public const string KeyGroup = "Test.Seeder.FirstLoad";
        public static string SeederName => typeof(FirstLoadSeeder).FullName ?? nameof(FirstLoadSeeder);
        public static int ApplyViewsCalls { get; private set; }
        public static int SeedDataCalls { get; private set; }

        public static void Reset()
        {
            ApplyViewsCalls = 0;
            SeedDataCalls = 0;
        }

        protected override Task ApplyViews(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            ApplyViewsCalls++;
            return Task.CompletedTask;
        }

        protected override Task SeedData(AppDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            SeedDataCalls++;
            db.GenericAttributes.Add(BuildAttribute(KeyGroup));
            return Task.CompletedTask;
        }
    }

    private static GenericAttribute BuildAttribute(string keyGroup) =>
        new()
        {
            EntityId = Guid.NewGuid(),
            KeyGroup = keyGroup,
            Key = Guid.NewGuid().ToString("N"),
            Type = typeof(string).FullName ?? "string",
            Value = "seeded"
        };
}
