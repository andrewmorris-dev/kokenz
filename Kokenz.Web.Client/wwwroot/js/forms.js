// Minimal helper used by the web-host (/profiles) auto-select flow.
//
// Why this exists in a Blazor app:
// - Selecting a profile for the *web host* must POST to `/api/gateway/profiles/select` because that endpoint:
//   - validates antiforgery (we render `<AntiforgeryToken />` in the form), and
//   - sets the HttpOnly device-session cookie (`Kokenz.DeviceSession`), then
//   - redirects to the returnUrl (/app by default).
// - Blazor `NavigationManager` can only navigate via GET, and HttpOnly cookies cannot be set from client code.
//
// If you remove this, ensure there is another mechanism that performs a POST navigation to the cookie-based
// select endpoint (or replace the flow with a server-side selection endpoint that sets the cookie).
export function submitFormById(formId) {
  const form = document.getElementById(formId);
  if (!form) {
    return false;
  }

  form.submit();
  return true;
}
