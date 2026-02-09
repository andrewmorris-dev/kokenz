using FluentValidation;
using FluentValidation.Results;
using Kokenz.Shared.Results;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Kokenz.Web.Shared.Auth.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kokenz.Test.Unit.Modules.Gateway;

public sealed class ForgotPasswordPageServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendAsyncReturnsSuccessMessageAndCallsHandler()
    {
        var handler = new SuccessHandler();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ForgotPasswordPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ForgotPasswordPageService>.Instance);

        var result = await service.SendAsync("parent@kokenz.local", "https://app.kokenz.com");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Message.ShouldBe("If an account exists, a reset link has been sent.");
        handler.LastRequest.ShouldNotBeNull();
        handler.LastRequest!.Email.ShouldBe("parent@kokenz.local");
        handler.LastRequest.BaseUrl.ShouldBe("https://app.kokenz.com");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendAsyncMapsValidationFailures()
    {
        var failures = new[]
        {
            new ValidationFailure("Email", "Email is required.")
        };
        var handler = new ThrowingHandler(new ValidationException(failures));

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ForgotPasswordPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ForgotPasswordPageService>.Instance);

        var result = await service.SendAsync(" ", " ");

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        result.Problem.Errors.ShouldNotBeNull();
        result.Problem.Errors!.ShouldContainKey("Email");
        result.Problem.Errors["Email"].ShouldContain("Email is required.");
    }

    private sealed class SuccessHandler : IHandler<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>
    {
        public RequestPasswordResetLink.Request? LastRequest { get; private set; }

        public Task<RequestPasswordResetLink.Response> Execute(
            RequestPasswordResetLink.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new RequestPasswordResetLink.Response());
        }
    }

    private sealed class ThrowingHandler(Exception exception)
        : IHandler<RequestPasswordResetLink.Request, RequestPasswordResetLink.Response>
    {
        public Task<RequestPasswordResetLink.Response> Execute(
            RequestPasswordResetLink.Request request,
            CancellationToken cancellationToken) => throw exception;
    }
}
