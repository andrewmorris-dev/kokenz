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

public sealed class ManageEmailPageServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendVerificationAsyncReturnsSuccessMessageAndCallsHandler()
    {
        var handler = new ResendHandler();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ManageEmailPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ManageEmailPageService>.Instance);

        var result = await service.SendVerificationAsync("parent@kokenz.local", "https://app.kokenz.com");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Message.ShouldBe("Verification email sent. Please check your email.");
        handler.LastRequest.ShouldNotBeNull();
        handler.LastRequest!.Email.ShouldBe("parent@kokenz.local");
        handler.LastRequest.BaseUrl.ShouldBe("https://app.kokenz.com");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendVerificationAsyncMapsValidationFailures()
    {
        var failures = new[]
        {
            new ValidationFailure("Email", "Email is required.")
        };
        var handler = new ThrowingHandler<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>(
            new ValidationException(failures));

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ManageEmailPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ManageEmailPageService>.Instance);

        var result = await service.SendVerificationAsync(" ", " ");

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        result.Problem.Errors.ShouldNotBeNull();
        result.Problem.Errors!.ShouldContainKey("Email");
        result.Problem.Errors["Email"].ShouldContain("Email is required.");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendChangeAsyncReturnsSuccessMessageAndCallsHandler()
    {
        var handler = new ChangeHandler();

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<RequestEmailChangeConfirmation.Request, RequestEmailChangeConfirmation.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ManageEmailPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ManageEmailPageService>.Instance);

        var result = await service.SendChangeAsync("new@kokenz.local", "https://app.kokenz.com");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.Message.ShouldBe("Confirmation link to change email sent. Please check your email.");
        handler.LastRequest.ShouldNotBeNull();
        handler.LastRequest!.NewEmail.ShouldBe("new@kokenz.local");
        handler.LastRequest.BaseUrl.ShouldBe("https://app.kokenz.com");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task SendChangeAsyncMapsValidationFailures()
    {
        var failures = new[]
        {
            new ValidationFailure("NewEmail", "New email is required.")
        };
        var handler = new ThrowingHandler<RequestEmailChangeConfirmation.Request, RequestEmailChangeConfirmation.Response>(
            new ValidationException(failures));

        var services = new ServiceCollection();
        services.AddSingleton<IHandler<RequestEmailChangeConfirmation.Request, RequestEmailChangeConfirmation.Response>>(handler);
        var provider = services.BuildServiceProvider();

        var invoker = new HandlerInvoker(Array.Empty<IHandlerDecorator>(), provider);
        var service = new ManageEmailPageService(
            invoker,
            Array.Empty<IExceptionProblemMapper>(),
            NullLogger<ManageEmailPageService>.Instance);

        var result = await service.SendChangeAsync(" ", " ");

        result.IsSuccess.ShouldBeFalse();
        result.Problem.ShouldNotBeNull();
        result.Problem!.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        result.Problem.Errors.ShouldNotBeNull();
        result.Problem.Errors!.ShouldContainKey("NewEmail");
        result.Problem.Errors["NewEmail"].ShouldContain("New email is required.");
    }

    private sealed class ResendHandler : IHandler<ResendEmailConfirmation.Request, ResendEmailConfirmation.Response>
    {
        public ResendEmailConfirmation.Request? LastRequest { get; private set; }

        public Task<ResendEmailConfirmation.Response> Execute(
            ResendEmailConfirmation.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new ResendEmailConfirmation.Response());
        }
    }

    private sealed class ChangeHandler : IHandler<RequestEmailChangeConfirmation.Request, RequestEmailChangeConfirmation.Response>
    {
        public RequestEmailChangeConfirmation.Request? LastRequest { get; private set; }

        public Task<RequestEmailChangeConfirmation.Response> Execute(
            RequestEmailChangeConfirmation.Request request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new RequestEmailChangeConfirmation.Response());
        }
    }

    private sealed class ThrowingHandler<TRequest, TResponse>(Exception exception) : IHandler<TRequest, TResponse>
        where TRequest : class
    {
        public Task<TResponse> Execute(TRequest request, CancellationToken cancellationToken)
            => throw exception;
    }
}
