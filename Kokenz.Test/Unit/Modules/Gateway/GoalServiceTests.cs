using Kokenz.Shared.App.Goals;
using GatewayGoalService = Kokenz.Web.Modules.Gateway.Services.GoalService;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Shared.Media.Assets;
using Kokenz.Web.Shared.Planning.Goals;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Unit.Modules.Gateway;

public sealed class GoalServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task CreateReturnsUploadedStatusWhenAttachFails()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IHandler<,>), typeof(ThrowingHandler<,>));

        var createHandler = new CreateGoalHandler();
        services.AddSingleton<IHandler<CreateGoal.Request, CreateGoal.Response>>(createHandler);

        var uploadHandler = new UploadAssetHandler();
        services.AddSingleton<IHandler<UploadAsset.Request, UploadAsset.Response>>(uploadHandler);

        var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var goalService = new GatewayGoalService(invoker, Array.Empty<IExceptionProblemMapper>());

        await using var stream = new MemoryStream(new byte[] { 0x6C, 0x65 });
        var upload = new GoalImageUpload("lego.png", "image/png", stream, stream.Length);

        var result = await goalService.Create(
            "Trip",
            tokenCost: 100,
            redemptionRequiresApproval: true,
            upload,
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();

        var value = result.Value!;
        value.GoalId.ShouldBe(createHandler.GoalId);
        value.MediaAssetId.ShouldBe(uploadHandler.AssetId);
        value.ImageStatus.ShouldBe(GoalImageStatus.Uploaded);
        value.ImageError.ShouldNotBeNull();
        value.ImageError.ShouldContain("Image uploaded but could not be attached.");
        value.ImageError.ShouldContain("Attach failed.");
        value.MediaDownloadUrl.ShouldBe(uploadHandler.DownloadUrl);
    }

    private sealed class CreateGoalHandler : IHandler<CreateGoal.Request, CreateGoal.Response>
    {
        public Guid GoalId { get; } = Guid.NewGuid();

        public Task<CreateGoal.Response> Execute(CreateGoal.Request request, CancellationToken cancellationToken) =>
            Task.FromResult(new CreateGoal.Response(GoalId));
    }

    private sealed class UploadAssetHandler : IHandler<UploadAsset.Request, UploadAsset.Response>
    {
        public Guid AssetId { get; } = Guid.NewGuid();
        public string DownloadUrl { get; } = "/api/media/assets/test";

        public Task<UploadAsset.Response> Execute(UploadAsset.Request request, CancellationToken cancellationToken)
        {
            request.File.ShouldNotBeNull();
            request.File.ShouldBeAssignableTo<IFormFile>();
            return Task.FromResult(new UploadAsset.Response(AssetId, "lego.png", "image/png", 2, DownloadUrl));
        }
    }

    private sealed class ThrowingHandler<TRequest, TResponse> : IHandler<TRequest, TResponse>
    {
        public Task<TResponse> Execute(TRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Attach failed.");
    }
}
