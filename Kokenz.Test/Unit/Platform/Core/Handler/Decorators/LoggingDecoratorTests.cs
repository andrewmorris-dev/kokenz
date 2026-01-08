using System.Security.Claims;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Handler.Decorators;
using Microsoft.Extensions.Logging;

namespace Kokenz.Test.Unit.Platform.Core.Handler.Decorators;

public static class LoggingDecoratorTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class InvokeShould
    {
        [Fact]
        public async Task LogSuccessAndReturnResult()
        {
            var logger = new TestLogger<LoggingDecorator>();
            var accessor = new HandlerContextAccessor();
            var decorator = new LoggingDecorator(logger, accessor);

            using var scope = accessor.Set(new HandlerContext("user", "req", "corr", "idem"));

            var result = await decorator.Invoke<HandlerContext, int>((_, _) => Task.FromResult(42), new HandlerContext(null, null, null, null), CancellationToken.None);

            result.ShouldBe(42);
            logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information && entry.Message.Contains("Handled", StringComparison.Ordinal));
        }

        [Fact]
        public async Task LogFailuresAndRethrow()
        {
            var logger = new TestLogger<LoggingDecorator>();
            var accessor = new HandlerContextAccessor();
            var decorator = new LoggingDecorator(logger, accessor);

            await Should.ThrowAsync<InvalidOperationException>(() =>
                decorator.Invoke<string, string>((_, _) => throw new InvalidOperationException("boom"), "request", CancellationToken.None));

            logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Error && entry.Exception is InvalidOperationException);
        }

        [Fact]
        public async Task LogCanceledOperations()
        {
            var logger = new TestLogger<LoggingDecorator>();
            var accessor = new HandlerContextAccessor();
            var decorator = new LoggingDecorator(logger, accessor);

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Should.ThrowAsync<OperationCanceledException>(() =>
                decorator.Invoke<string, string>((_, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    return Task.FromResult("ok");
                }, "request", cts.Token));

            logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Exception is OperationCanceledException);
        }
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => new Scope();

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }

        private sealed class Scope : IDisposable
        {
            public void Dispose()
            {
            }
        }

        public sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);
    }
}
