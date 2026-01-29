# kokenz

## Docs
- Stripe integration notes: `docs/stripe-integration.md`
- Aspire Dev Tunnels (MAUI + Web): `docs/aspire-dev-tunnels.md`
- Dev tunnel IDs for external auth are documented in `docs/aspire-dev-tunnels.md`.

## UI routes
- `/app` renders the AppKit layout (mobile-style UI) on both MAUI and the web host.
- All other routes render the standard web layout.
- Profile selector UI routes: `/app/profiles` (AppKit) and `/profiles` (web).

## Testing note (ephemeral tunnels)
For automated tests and parallel runs, use **ephemeral dev tunnels** and disable external providers in the test fixture.  
Details and sample env vars are in `docs/aspire-dev-tunnels.md`.

## Test startup troubleshooting
If integration tests hang during Aspire `StartAsync` but containers are Ready, ensure DevTunnels/MAUI are disabled
for tests (see `docs/aspire-dev-tunnels.md`) and verify config precedence with `appsettings.Development.json`.

## MAUI OIDC (production readiness notes)
Local dev uses a custom URI scheme (`kokenz://auth-callback`) so the MAUI app can receive the OIDC callback after the system browser completes login.
This is intentionally scoped to Development today because:
- Redirect URIs must be explicitly registered in Duende for each environment.
- Production redirects should be stable, verified, and align with your app’s final bundle IDs and signing.
- External providers (Google, Apple, etc.) require exact redirect URIs and approved domains.

When you move beyond local/dev and toward real environments, you must:
- Add the final redirect URI(s) to `Auth:AppClient:RedirectUris` and `Auth:AppClient:PostLogoutRedirectUris` in the environment’s config.
- Ensure the MAUI app uses the same ClientId (`Auth:AppClient:ClientId`) as Duende.
- Register/approve those redirect URIs with any external providers you enable.

