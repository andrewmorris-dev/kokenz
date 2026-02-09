using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Pricing;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Billing.Plans;

namespace Kokenz.Web.Modules.Gateway.Services;

public sealed class PricingCatalogService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers)
{
    private const string DefaultChannel = "web";

    public async Task<Result<IReadOnlyList<PricingPlanModel>>> GetPlans(string? channel, CancellationToken cancellationToken = default,
        string? failureTitle = null)
    {
        try
        {
            var resolvedChannel = string.IsNullOrWhiteSpace(channel) ? DefaultChannel : channel;
            var response = await handler.Execute<GetPlans.Request, GetPlans.Response>(
                new GetPlans.Request(resolvedChannel),
                cancellationToken);

            var plans = response.Plans.Select(MapPlan).ToList();
            return Result<IReadOnlyList<PricingPlanModel>>.Success(plans);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return GatewayResultMapper.FromException<IReadOnlyList<PricingPlanModel>>(
                exception,
                problemMappers,
                failureTitle ?? "Failed to load pricing.");
        }
    }

    private static PricingPlanModel MapPlan(GetPlans.PlanSummary plan)
        => new(
            plan.Id,
            plan.Key,
            plan.DisplayName,
            plan.Type,
            plan.TrialDays,
            plan.IsDefault,
            plan.Prices
                .Select(price => new PricingPlanPriceModel(
                    price.Id,
                    price.Interval,
                    price.Channel,
                    price.Currency,
                    price.AmountCents,
                    price.Provider,
                    price.StartsOn,
                    price.EndsOn))
                .ToList(),
            plan.Promotions
                .Select(promotion => new PricingPromotionModel(
                    promotion.Id,
                    promotion.Channel,
                    promotion.Label,
                    promotion.Note,
                    promotion.StartsOn,
                    promotion.EndsOn))
                .ToList());
}
