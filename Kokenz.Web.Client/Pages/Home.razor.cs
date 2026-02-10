using Kokenz.Web.Client.Models.Home;
using Kokenz.Web.Client.Models.Pricing;
using Kokenz.Web.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Web.Client.Pages;

public class HomePageComponent : ComponentBase, IDisposable
{
    private const string HomeStateKey = "home-page";
    private PersistingComponentStateSubscription? _persistingSubscription;
    private HomePageModel? _homeData;
    private bool _disposed;

    [Inject]
    protected IHomePageService HomePageService { get; set; } = null!;

    [Inject]
    protected PersistentComponentState ComponentState { get; set; } = null!;

    protected IReadOnlyList<PricingPlanViewModel> Plans { get; private set; } = PricingPlanPresenter.ForHome(null);

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _persistingSubscription ??= ComponentState.RegisterOnPersisting(PersistState);

        if (!ComponentState.TryTakeFromJson(HomeStateKey, out HomePageModel? data))
        {
            data = await TryLoadHomeAsync();
        }

        _homeData = data;
        Plans = PricingPlanPresenter.ForHome(data);
    }

    private async Task<HomePageModel?> TryLoadHomeAsync()
    {
        try
        {
            var result = await HomePageService.Get(cancellationToken: CancellationToken.None);
            return result.IsSuccess ? result.Value : null;
        }
        catch
        {
            return null;
        }
    }

    private Task PersistState()
    {
        if (_homeData is not null)
        {
            ComponentState.PersistAsJson(HomeStateKey, _homeData);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _persistingSubscription?.Dispose();
            _persistingSubscription = null;
        }

        _disposed = true;
    }
}
