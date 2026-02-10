using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Pricing;
using Kokenz.Web.Client.Services;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Web.Client.Pages;

public class PricingPageComponent : ComponentBase, IDisposable
{
    private const string PricingStateKey = "pricing-page";
    private PersistingComponentStateSubscription? _persistingSubscription;
    private PricingPageModel? _pricingData;
    private bool _disposed;

    [Inject]
    protected IPricingPageService PricingPageService { get; set; } = null!;

    [Inject]
    protected PersistentComponentState ComponentState { get; set; } = null!;

    protected IReadOnlyList<PricingPlanViewModel> Plans { get; private set; } = PricingPlanPresenter.ForPricing(null);
    protected ResultProblem? LoadProblem { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _persistingSubscription ??= ComponentState.RegisterOnPersisting(PersistState);

        if (!ComponentState.TryTakeFromJson(PricingStateKey, out PricingPageModel? data))
        {
            var result = await TryLoadPricingAsync();
            data = result.IsSuccess ? result.Value : null;
            LoadProblem = result.Problem;
        }
        else
        {
            LoadProblem = null;
        }

        _pricingData = data;
        Plans = PricingPlanPresenter.ForPricing(data);
    }

    private async Task<Result<PricingPageModel>> TryLoadPricingAsync()
    {
        try
        {
            return await PricingPageService.Get(cancellationToken: CancellationToken.None);
        }
        catch
        {
            var problem = new ResultProblem(
                "Pricing is temporarily unavailable.",
                "Showing default pricing for now.",
                500);

            return Result<PricingPageModel>.Failure(problem);
        }
    }

    private Task PersistState()
    {
        if (_pricingData is not null)
        {
            ComponentState.PersistAsJson(PricingStateKey, _pricingData);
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
