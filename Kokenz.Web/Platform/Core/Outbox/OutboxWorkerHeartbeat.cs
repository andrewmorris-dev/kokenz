using System.Threading;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Tracks the outbox worker heartbeat for readiness checks.
/// </summary>
public sealed class OutboxWorkerHeartbeat
{
    private long _lastBeatTicks;
    private long _lastFailureTicks;
    private string? _lastError;

    public OutboxWorkerHeartbeat()
    {
        Beat();
    }

    public DateTimeOffset LastBeat =>
        new(Interlocked.Read(ref _lastBeatTicks), TimeSpan.Zero);

    public DateTimeOffset? LastFailure
    {
        get
        {
            var ticks = Interlocked.Read(ref _lastFailureTicks);
            return ticks == 0 ? null : new DateTimeOffset(ticks, TimeSpan.Zero);
        }
    }

    public string? LastError => Volatile.Read(ref _lastError);

    public void Beat()
    {
        Interlocked.Exchange(ref _lastBeatTicks, DateTimeOffset.UtcNow.UtcTicks);
    }

    public void MarkFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Volatile.Write(ref _lastError, exception.Message);
        Interlocked.Exchange(ref _lastFailureTicks, DateTimeOffset.UtcNow.UtcTicks);
    }
}
