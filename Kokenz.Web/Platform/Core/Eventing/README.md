# Eventing System

This folder contains the core eventing infrastructure for Kokenz. It is written
for first-time readers and explains how domain events, integration events, the
outbox, and background processing work together.

## What this system provides

- In-process domain event dispatch to react to aggregate changes.
- Reliable integration events via an outbox table (no external broker required).
- Background fan-out of integration events to multiple handlers.
- Multi-instance safety using database locks.
- Retention cleanup for old processed/dead outbox messages.

## Vocabulary

### Domain event
A domain event is raised by an aggregate while applying business rules. Domain
events are dispatched in-process during `KokenzDb.SaveChangesAsync` before the
database commit. Use them to coordinate domain-side reactions and to enqueue
integration events.

Rules of thumb:
- Do not call `SaveChanges` inside domain event handlers.
- Keep handlers deterministic and transaction-friendly.
- Prefer side effects that can be expressed as new state or outbox messages.

### Integration event (outbox event)
An integration event is a message intended for other modules or external
processes. Integration events implement `IOutboxEvent` and are persisted to the
outbox table. They are processed asynchronously by a background worker.

Stable naming:
- Use `[OutboxEvent("planning.goals.created")]` to define the stable name.
- Optional aliases help with versioning.
- Enforcement can be enabled so all `IOutboxEvent` types in selected assemblies
  must declare the attribute.

## End-to-end flow

1) Aggregate raises a domain event.
2) `KokenzDb.SaveChangesAsync` dispatches domain events before commit.
3) Domain event handler enqueues one or more integration events to the outbox.
4) The database commit persists both entity changes and outbox rows atomically.
5) `OutboxWorker` schedules `OutboxProcessor`, which claims outbox rows and dispatches integration handlers.
6) Each message is marked Processed, retried, or moved to Dead.

## Components and behavior

### Dispatcher
`IEventDispatcher` executes all `IEventHandler<T>` handlers for an event.

Behavior:
- Domain events: fail-fast. First handler error stops the dispatch.
- Integration events: can be configured to continue on handler errors so all
  handlers run. After dispatch, errors are still raised to trigger retries.

### Registry
`IEventRegistry` maps a stable event name to a CLR type for safe deserialization
of outbox payloads. The registry scans application assemblies and registers each
`IOutboxEvent` by its stable name (and any aliases).

### Outbox queue
`IOutboxQueue` persists integration events to the outbox table. It stores:
- `MessageType` (stable event name).
- `PayloadJson`.
- `HeadersJson` (optional).
- `CorrelationId` and `DedupKey`.
- `Status`, `AttemptCount`, and timestamps.

`Enqueue` does not call `SaveChanges`. The outbox row is persisted as part of
the same unit of work when `SaveChangesAsync` executes.

### Outbox worker
`OutboxWorker` schedules `IOutboxProcessor` to claim batches, deserialize events,
and dispatch handlers. It uses lock fields to ensure only one worker processes a
message at a time. `IOutboxProcessor` can optionally filter by message type for
manual or test-driven processing.

Failure handling:
- On failure, the message is scheduled for retry with backoff.
- After max attempts, it is moved to Dead.

### Retention
`OutboxRetentionProcessor` deletes old `Processed` and `Dead` rows based on
retention policy. It is executed by `OutboxRetentionWorker`.

Notes:
- Uses a Postgres advisory lock to avoid multi-instance conflicts.
- Uses `ProcessedOn` for processed retention and `LastModifiedOn` for dead
  retention.

## Outbox table: status and fields

### Status values
- Pending: ready to be claimed.
- Processing: claimed and locked by a worker.
- Processed: successfully dispatched.
- Dead: failed after max retry attempts.

### Important fields
- `MessageType`: stable event name used for deserialization.
- `PayloadJson`: serialized event payload.
- `HeadersJson`: optional metadata map.
- `AttemptCount` and `NextAttemptOn`: retry tracking.
- `LockId` and `UnlockedOn`: claim coordination.
- `ProcessedOn` and `LastError`: success/failure tracking.
- `CreatedOn` and `LastModifiedOn`: audit timestamps.
- `DedupKey` and `CorrelationId`: idempotency and tracing.

## Failure and retry behavior

- Delivery is at-least-once. Handlers must be idempotent.
- If any integration handler fails, the message is retried.
- With continue-on-error enabled, other handlers still run before the retry.
- Domain event failures stop dispatch to protect transactional consistency.

## Configuration

All settings live under the `Outbox` section.

```json
{
  "Outbox": {
    "Enabled": true,
    "WorkerCount": 1,
    "BatchSize": 50,
    "PollSeconds": 5,
    "LockSeconds": 30,
    "MaxAttempts": 5,
    "RetryBaseSeconds": 5,
    "RetryMaxSeconds": 3600,
    "RetryJitterSeconds": 2,
    "Dispatcher": {
      "ContinueOnHandlerErrorForOutboxEvents": true
    },
    "Registry": {
      "RequireAttribute": true,
      "EnforceAssemblyPrefixes": [ "Kokenz.Web", "Kokenz.Shared" ]
    },
    "Monitoring": {
      "Enabled": true,
      "MaxBacklog": 200,
      "MaxOldestMinutes": 15,
      "MaxDeadCount": 0,
      "MaxDeadMinutes": 0,
      "WorkerStaleMinutes": 0
    },
    "Admin": {
      "Enabled": false,
      "Policy": "RequireAdmin",
      "MaxPageSize": 100
    },
    "Retention": {
      "Enabled": true,
      "ProcessedRetentionDays": 14,
      "DeadRetentionDays": 30,
      "BatchSize": 500,
      "MaxBatchesPerRun": 5,
      "PollMinutes": 60
    }
  }
}
```

## Adding a new integration event

1) Define the event:
```csharp
[OutboxEvent("my.feature.created")]
public sealed record MyFeatureCreated(Guid Id) : IOutboxEvent;
```

2) Enqueue it from a domain event handler:
```csharp
public sealed class MyDomainEventHandler(IOutboxQueue outbox) : IEventHandler<MyDomainEvent>
{
    public Task Handle(MyDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        outbox.Enqueue(new MyFeatureCreated(domainEvent.Id), domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
```

## Adding an integration event handler

```csharp
public sealed class MyIntegrationHandler : IEventHandler<MyFeatureCreated>
{
    public Task Handle(MyFeatureCreated @event, CancellationToken cancellationToken)
    {
        // Idempotent work here.
        return Task.CompletedTask;
    }
}
```

## Operational notes and best practices

- Use `DedupKey` to prevent duplicate outbox rows in the same unit of work.
- Use `CorrelationId` to trace related work across handlers.
- Keep integration handlers idempotent (outbox is at-least-once).
- Multi-instance safe: outbox claim and retention both use database locking.
