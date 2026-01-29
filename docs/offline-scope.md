# Offline Scope - Phase 1 (Profiles First)

## Purpose
This document defines the Phase 1 offline-first scope for Kokenz, starting with profiles so we can validate the offline infrastructure against the existing profile selection UI. It also sets the conflict-resolution stance and outlines Phase 1.1 (chores + goals) as the next increment.

## High-Level Goals
- Let users view and select profiles offline.
- Allow parent approvals offline via local PIN verification.
- Provide a shared offline foundation that MAUI (SQLite + EF Core) and WASM/PWA (IndexedDB) both use.
- Keep the server as the system of record; local changes are queued and synced.

## Phase 1 Scope (Profiles)
### Included
- Offline profile list: Load profiles from local store when offline.
- Offline profile selection: Allow users to select an active profile offline; persist it locally.
- Parent PIN offline unlock: Allow parent actions offline after local PIN verification.
- Sync foundation: Command queue + delta sync framework in place (even if profiles do not use all of it yet).

### Deferred to Phase 1.1 (Chores + Goals)
- Offline creation/completion/approval of chores and goals.
- Token/ledger updates and more complex conflict handling.

### Potential Phase 1.2 (Profiles - optional)
- Offline create/rename profile if desired (requires conflict policy on names/duplicates).

## Local Data Model (Profiles)
Stored in the local adapter (SQLite/IndexedDB) with a shared DTO shape.

Profiles table / store
- ProfileId (Guid)
- DisplayName (string)
- Type (parent|child)
- IsActive (bool)
- RequiresPin (bool)
- PinLockoutUntil (DateTimeOffset?)
- LastModifiedOn (DateTimeOffset)

ActiveProfile state
- ProfileId
- SelectedAt

LocalParentUnlock
- ProfileId
- Verifier (hash or encrypted hash)
- VerifiedAt
- ExpiresAt

## Offline PIN Strategy (Phase 1)
- Offline parent approvals are allowed on devices where the parent has previously verified PIN.
- Store a derived verifier locally:
  - MAUI: store in SecureStorage (encrypted at rest).
  - WASM/PWA: store in IndexedDB, encrypted via WebCrypto (AES-GCM) using a key derived from a per-device random secret.
- TTL recommended (e.g., 30 days) with forced re-verify after expiry.
- Never store raw PIN.

## Client Store Events (Prefab-style)
Use store-scoped .NET events for cross-component UI updates (not a generic event bus).

Examples
- ProfileStore.ProfileChanged
- SyncStateStore.SyncChanged

Usage
- Components subscribe and call StateHasChanged on change.
- Events are for UI refresh only; they do not replace handler decorators.

## Conflict Resolution - Opinionated Defaults
Because profiles are relatively static, Phase 1 uses conservative rules:

- Profile list: server is the source of truth. Local data is a cache.
- Profile selection: local-only state; no server conflict.
- PIN unlock: local-only state; no server conflict.
- Future profile edits (if enabled later):
  - DisplayName -> last-write-wins (with server audit)
  - Enable/Disable child -> server-wins if conflicts detected

For chores/goals (Phase 1.1), expect:
- Create commands: idempotent using client-generated IDs.
- Status transitions (complete/approve): server-wins if the action is no longer valid; client receives conflict and marks for review.
- Simple metadata (rename/description): last-write-wins if no business constraints.

## Sync Infrastructure - Phase 1 Expectations
Even though profiles do not heavily exercise sync, the plumbing should exist:

- Command Queue: persists locally, used for future phases.
- Sync Endpoint Skeleton: accepts batches + returns deltas.
- Idempotency: all commands carry a ClientCommandId.
- Delta Pull: returns profile updates since last sync.

## Request Flow (Create Profile)

### Interactive Server render mode (online only)
- The page calls IProfileService.
- DI provides the server implementation directly (no HTTP round trip).
- Server handlers execute and persist to the database.
- UI updates from the response.
- Local storage and command queue are not used in this mode.

Diagram (Interactive Server)

[ProfilePage]
    -> IProfileService (server implementation)
        -> Server Handlers -> DB
    <- Response

### WebAssembly / PWA render mode (local-first)
- The page calls IProfileService.
- DI provides the client implementation.
- Client handler pipeline runs:
  1) Validation (FluentValidation)
  2) Local projection (writes ProfileStore)
  3) Enqueue command (offline queue)
  4) Sync trigger (if online)
- ProfileStore raises ProfileChanged; UI refreshes.
- Sync worker posts commands to /api/sync/commands.
- Server handlers apply changes and return results.
- Client reconciles local projection and raises ProfileChanged again if needed.

Diagram (WebAssembly / PWA)

[ProfilePage]
    -> IProfileService (client implementation)
        -> Validation
        -> Local Projection -> ProfileStore.ProfileChanged
        -> Enqueue Command
        -> Sync Trigger
    -> UI refresh (ProfileChanged)
        -> Sync Worker -> /api/sync/commands -> Server Handlers -> DB -> Result
        -> Reconcile Local -> ProfileStore.ProfileChanged

## Interactive Auto Switch (Server -> WASM)
When the app hydrates into a client runtime, run a bootstrap sync:
- Fetch latest profiles from the server.
- Merge into the local store using LastModifiedOn and pending flags.
- Do not overwrite local pending changes with older server data.
- Raise ProfileChanged to refresh UI.

Render runtime gating (Prefab-style)
- Storage access is only enabled after the app is interactive.
- Use a RenderRuntime check to avoid JS storage calls during static/server renders.

## Success Criteria (Phase 1)
- Profile UI works when offline using cached profiles.
- Selecting a profile offline persists and survives app restart.
- Parent PIN can be verified offline (if previously verified).
- No server calls required to navigate the profile selection UI when offline.

---

## Phase 1.1 Preview (Chores + Goals)
- Offline creation and completion of chores/goals.
- Parent approvals allowed offline with local PIN.
- Command queue becomes the primary write path when offline.
- Conflict handling introduced for state transitions.

If approved, Phase 2 will implement the shared offline core and platform adapters based on this scope.
