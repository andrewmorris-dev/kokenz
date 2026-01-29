# Kokenz.Shared

This project contains shared UI and domain-facing logic used by both the MAUI (Blazor Hybrid) app and the Blazor WebAssembly/PWA.

## Offline-First Action Plan (Shared Reference)

### Goals
- Provide an offline-first experience where parents and children can create and complete chores without immediate server access.
- Keep the offline logic cohesive and shared across platforms via Blazor Hybrid.
- Use SQLite + EF Core on MAUI and IndexedDB on WebAssembly/PWA to minimize footprint.
- Implement reliable sync with a command queue and idempotency.
- Preserve security expectations (auth, profiles, parent PIN) in offline mode.

### Constraints
- Keep cognitive load low and the codebase cohesive.
- Avoid heavy runtime dependencies for the browser.
- Share the offline "brain" in this project; keep storage adapters platform-specific.
- Treat the server as the system of record.

### Desired User Experience
- Offline users can create/complete chores and see local updates instantly.
- When connectivity returns, changes sync automatically in the background.
- Conflicts are handled gracefully with clear UI states (Pending, Synced, Conflict, Failed).
- Parent approvals can be gated by a local PIN when offline; otherwise they queue.
- Users can see offline/syncing status at all times.

### Architecture Summary
- Shared offline core in `Kokenz.Shared/Offline`: commands, projections, sync logic, DTOs.
- MAUI storage adapter: SQLite + EF Core.
- WASM/PWA storage adapter: IndexedDB via JS interop.
- Sync endpoints on the server: batch command upload + delta download.
- Idempotency keys to prevent duplicate writes.
- Optimistic concurrency to surface conflicts (RowVersion-based).

### Request Flow (Profiles)
- Interactive Server: page calls the server implementation of `IProfileService` directly (no HTTP round trip).
- WebAssembly/PWA: page calls the client implementation, which does local projection + queue + sync.
- Detailed flow and diagrams: docs/offline-scope.md.

---

## Execution Plan

### Phase 1 — Define Offline Scope and Domain
- Decide which entities are offline-capable (start with chores, goals, profiles).
- Define offline-permitted actions (child completes chore, parent approval, etc.).
- Specify conflict rules per action (server-wins, last-write-wins, or merge).
- Define UI states and messaging for offline/pending/conflict.
- Document the offline contract for each action (input + output).

### Phase 2 — Shared Offline Core (Kokenz.Shared)
- Add `Kokenz.Shared/Offline` with shared DTOs and interfaces (no platform deps).
- Define `OfflineCommand` shape: `Id`, `Type`, `ProfileId`, `DeviceId`, `Payload`, `ClientTime`, `AttemptCount`, `Status`.
- Implement local projections so actions reflect immediately in the UI.
- Implement a sync orchestrator: upload pending commands, then pull server deltas.
- Add conflict resolution hooks per command type.

### Phase 3 — MAUI Storage (SQLite + EF Core)
- Create `OfflineDbContext` in the MAUI project using `Microsoft.EntityFrameworkCore.Sqlite`.
- Store data in `FileSystem.AppDataDirectory` and apply migrations at startup.
- Create tables for commands and projections (e.g., `OfflineCommands`, `Chores`, `Goals`).
- Implement `SqliteClientStore : IClientStore` backed by EF Core.

### Phase 4 — WASM/PWA Storage (IndexedDB)
- Implement `IndexedDbClientStore : IClientStore` using JS interop.
- Keep JS in a single module (`wwwroot/js/offlineStore.js`).
- Store the same projection shapes as MAUI for consistent shared logic.
- Version the DB schema for future upgrades.
- Keep data scoped per user/profile to avoid cross-account leakage.

### Phase 5 — Server Sync Endpoints
- Add `/api/sync/commands` to ingest command batches with idempotency.
- Add `/api/sync/changes?since=...` to return server deltas.
- Persist a `ClientCommandLog` for idempotency tracking.
- Apply commands via existing handlers (e.g., create goal, complete chore).
- Return per-command results (Accepted, Conflict, Rejected, Failed).

### Phase 6 — Auth and Profiles Offline
- Allow offline mode only after a successful online login on the device.
- MAUI: keep access/refresh tokens in SecureStorage.
- WASM/PWA: avoid refresh tokens; rely on cached profile data for offline UI.
- Enforce parent PIN locally for offline approvals when configured.

### Phase 7 — UI Integration
- Add an offline/syncing indicator in the app shell.
- Show "Pending" badges on offline actions.
- Provide a retry UI for failed commands.
- Add a "Sync now" action for manual refresh.
- Use cached profiles for offline profile selection.

### Phase 8 — Testing and Rollout
- Unit tests for command queue, projections, and conflict resolution.
- Integration tests for end-to-end sync and deltas.
- Browser tests for IndexedDB adapter and upgrade behavior.
- MAUI tests for SQLite persistence and migrations.
- Roll out in steps: offline read + queue, then offline approvals.

---

## Deliverables
- Shared offline core in `Kokenz.Shared/Offline`.
- Two storage adapters: MAUI SQLite + WASM IndexedDB.
- Server sync pipeline with idempotency and conflict handling.
- UI states for offline/syncing/conflict, consistent across platforms.

## Notes
This document is intended as a standalone reference for implementing offline-first support across MAUI and WASM/PWA while keeping logic cohesive and platform differences minimal.







