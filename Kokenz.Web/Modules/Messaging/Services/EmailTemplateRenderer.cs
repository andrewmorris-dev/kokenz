using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Messaging.Services;

public interface IEmailTemplateRenderer
{
    Task<string> RenderAsync<TComponent, TModel>(TModel model, CancellationToken cancellationToken)
        where TComponent : IComponent;

    Task<string> RenderAsync<TComponent>(
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken)
        where TComponent : IComponent;
}

public sealed class RazorComponentEmailTemplateRenderer : IEmailTemplateRenderer
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILoggerFactory _loggerFactory;

    public RazorComponentEmailTemplateRenderer(IServiceProvider serviceProvider, ILoggerFactory loggerFactory)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    }

    public Task<string> RenderAsync<TComponent, TModel>(TModel model, CancellationToken cancellationToken)
        where TComponent : IComponent
    {
        var parameters = new Dictionary<string, object?> { ["Model"] = model };
        return RenderAsync<TComponent>(parameters, cancellationToken);
    }

    public async Task<string> RenderAsync<TComponent>(
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken)
        where TComponent : IComponent
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var renderer = new HtmlRenderer(_serviceProvider, _loggerFactory);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameterView = ParameterView.FromDictionary(
                parameters is IDictionary<string, object?> dictionary
                    ? dictionary
                    : new Dictionary<string, object?>(parameters));
            var output = await renderer.RenderComponentAsync<TComponent>(parameterView);
            return output.ToHtmlString();
        });

        cancellationToken.ThrowIfCancellationRequested();
        return html;
    }
}
