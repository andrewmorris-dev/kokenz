using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Kokenz.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.Authentication;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Kokenz.Services;

public sealed class MauiAppAuthService : IAppAuthService, IAccessTokenProvider
{
    private const string AuthenticatedKey = "kokenz.auth.authenticated";
    private const string UserNameKey = "kokenz.auth.user";
    private const string AccessTokenKey = "kokenz.auth.access_token";
    private const string RefreshTokenKey = "kokenz.auth.refresh_token";
    private const string IdTokenKey = "kokenz.auth.id_token";
    private const string ExpiresAtKey = "kokenz.auth.expires_at";
    private const string DefaultClientId = "kokenz-app";
    private const string DefaultRedirectUri = "kokenz://auth-callback";
    private const string Scope = "openid profile email offline_access";
    private readonly IAppAuthorityResolver _authorityResolver;
    private readonly IConfiguration _configuration;
    private readonly string _clientId;
    private readonly string _redirectUri;

    public MauiAppAuthService(IAppAuthorityResolver authorityResolver, IConfiguration configuration)
    {
        _authorityResolver = authorityResolver;
        _configuration = configuration;
        _clientId = ResolveClientId();
        _redirectUri = ResolveRedirectUri();
        IsAuthenticated = Preferences.Default.Get(AuthenticatedKey, false);
        UserDisplayName = Preferences.Default.Get(UserNameKey, string.Empty);
        if (string.IsNullOrWhiteSpace(UserDisplayName))
        {
            UserDisplayName = null;
        }
    }

    public bool IsAuthenticated { get; private set; }
    public string? UserDisplayName { get; private set; }
    public event Action? AuthenticationStateChanged;

    public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        => SecureStorage.GetAsync(AccessTokenKey);

    public async Task<bool> BeginSignInAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var authority = _authorityResolver.ResolveAuthority();
            if (string.IsNullOrWhiteSpace(authority))
            {
                return false;
            }

            var discovery = await GetDiscoveryAsync(authority, cancellationToken);
            if (discovery is null)
            {
                return false;
            }

            discovery = NormalizeDiscovery(authority, discovery);

            var state = CreateState();
            var codeVerifier = CreateCodeVerifier();
            var codeChallenge = CreateCodeChallenge(codeVerifier);

            var authorizeUrl = BuildAuthorizeUrl(
                discovery.AuthorizationEndpoint,
                _clientId,
                _redirectUri,
                state,
                codeChallenge);

            var result = await WebAuthenticator.Default.AuthenticateAsync(new WebAuthenticatorOptions
            {
                Url = authorizeUrl,
                CallbackUrl = new Uri(_redirectUri),
                PrefersEphemeralWebBrowserSession = true
            });

            if (!result.Properties.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            if (result.Properties.TryGetValue("state", out var returnedState)
                && !string.Equals(state, returnedState, StringComparison.Ordinal))
            {
                return false;
            }

            var tokenResponse = await ExchangeCodeForTokensAsync(
                discovery.TokenEndpoint,
                code,
                _redirectUri,
                _clientId,
                codeVerifier,
                cancellationToken);

            if (tokenResponse is null)
            {
                return false;
            }

            await StoreTokensAsync(tokenResponse);
            UpdateUserFromIdToken(tokenResponse.IdToken);
            SetAuthenticated(true);

            return true;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    public Task<bool> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return Task.FromResult(false);
        }

        IsAuthenticated = true;
        UserDisplayName = email;
        Preferences.Default.Set(AuthenticatedKey, true);
        Preferences.Default.Set(UserNameKey, email);
        AuthenticationStateChanged?.Invoke();

        return Task.FromResult(true);
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        SetAuthenticated(false);
        UserDisplayName = null;
        Preferences.Default.Remove(UserNameKey);
        SecureStorage.Remove(AccessTokenKey);
        SecureStorage.Remove(RefreshTokenKey);
        SecureStorage.Remove(IdTokenKey);
        SecureStorage.Remove(ExpiresAtKey);

        return Task.CompletedTask;
    }

    private void SetAuthenticated(bool isAuthenticated)
    {
        IsAuthenticated = isAuthenticated;
        Preferences.Default.Set(AuthenticatedKey, isAuthenticated);
        AuthenticationStateChanged?.Invoke();
    }

    private async Task StoreTokensAsync(TokenResponse response)
    {
        await SecureStorage.SetAsync(AccessTokenKey, response.AccessToken);

        if (!string.IsNullOrWhiteSpace(response.RefreshToken))
        {
            await SecureStorage.SetAsync(RefreshTokenKey, response.RefreshToken);
        }

        if (!string.IsNullOrWhiteSpace(response.IdToken))
        {
            await SecureStorage.SetAsync(IdTokenKey, response.IdToken);
        }

        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(response.ExpiresIn).ToString("O");
        await SecureStorage.SetAsync(ExpiresAtKey, expiresAt);
    }

    private void UpdateUserFromIdToken(string? idToken)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return;
        }

        var claims = ReadJwtPayload(idToken);
        if (claims is null)
        {
            return;
        }

        var displayName = GetClaim(claims, "email")
                          ?? GetClaim(claims, "preferred_username")
                          ?? GetClaim(claims, "name");

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            UserDisplayName = displayName;
            Preferences.Default.Set(UserNameKey, displayName);
        }
    }

    private static string? GetClaim(Dictionary<string, string> claims, string claimType)
    {
        if (claims.TryGetValue(claimType, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return null;
    }

    private static Dictionary<string, string>? ReadJwtPayload(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        var payload = parts[1];
        payload = payload.Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            var document = JsonDocument.Parse(json);
            var claims = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    claims[property.Name] = property.Value.GetString() ?? string.Empty;
                }
            }

            return claims;
        }
        catch
        {
            return null;
        }
    }
    private string ResolveClientId()
    {
        var configured = _configuration["Auth:AppClient:ClientId"];
        return string.IsNullOrWhiteSpace(configured) ? DefaultClientId : configured;
    }

    private string ResolveRedirectUri()
    {
        var configured = _configuration["Auth:AppClient:RedirectUri"]
                         ?? _configuration["Auth:AppClient:RedirectUris:0"];
        return string.IsNullOrWhiteSpace(configured) ? DefaultRedirectUri : configured;
    }

    private static string CreateState()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncode(bytes);
    }

    private static string CreateCodeVerifier()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Base64UrlEncode(bytes);
    }

    private static string CreateCodeChallenge(string codeVerifier)
    {
        var bytes = Encoding.ASCII.GetBytes(codeVerifier);
        var hash = SHA256.HashData(bytes);
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private async Task<DiscoveryDocument?> GetDiscoveryAsync(string authority, CancellationToken cancellationToken)
    {
        var handler = CreateBackchannelHandler(authority);
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        var discoveryUrl = $"{authority.TrimEnd('/')}/.well-known/openid-configuration";
        var json = await client.GetStringAsync(discoveryUrl, cancellationToken);
        var document = JsonDocument.Parse(json);

        var root = document.RootElement;
        var authorizationEndpoint = root.GetProperty("authorization_endpoint").GetString();
        var tokenEndpoint = root.GetProperty("token_endpoint").GetString();
        var issuer = root.TryGetProperty("issuer", out var issuerElement) ? issuerElement.GetString() : null;

        if (string.IsNullOrWhiteSpace(authorizationEndpoint) || string.IsNullOrWhiteSpace(tokenEndpoint))
        {
            return null;
        }

        return new DiscoveryDocument(authorizationEndpoint!, tokenEndpoint!, issuer ?? authority);
    }

    private async Task<TokenResponse?> ExchangeCodeForTokensAsync(
        string tokenEndpoint,
        string code,
        string redirectUri,
        string clientId,
        string codeVerifier,
        CancellationToken cancellationToken)
    {
        var handler = CreateBackchannelHandler(tokenEndpoint);
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        var content = new FormUrlEncodedContent(new Dictionary<string, string?>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["client_id"] = clientId,
            ["code_verifier"] = codeVerifier
        });

        var response = await client.PostAsync(tokenEndpoint, content, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var accessToken = root.GetProperty("access_token").GetString();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var refreshToken = root.TryGetProperty("refresh_token", out var refreshTokenElement)
            ? refreshTokenElement.GetString()
            : null;

        var idToken = root.TryGetProperty("id_token", out var idTokenElement)
            ? idTokenElement.GetString()
            : null;

        var expiresIn = root.TryGetProperty("expires_in", out var expiresInElement)
            ? expiresInElement.GetInt32()
            : 3600;

        return new TokenResponse(accessToken!, refreshToken, idToken, expiresIn);
    }

    private static HttpClientHandler CreateBackchannelHandler(string authority)
    {
        var handler = new HttpClientHandler();

#if DEBUG
        if (Uri.TryCreate(authority, UriKind.Absolute, out var uri)
            && string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
        }
#endif

        return handler;
    }

    private static Uri BuildAuthorizeUrl(
        string authorizeEndpoint,
        string clientId,
        string redirectUri,
        string state,
        string codeChallenge)
    {
        var query = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["scope"] = Scope,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256",
            ["state"] = state
        };

        var builder = new StringBuilder(authorizeEndpoint);
        builder.Append(authorizeEndpoint.Contains('?', StringComparison.Ordinal) ? "&" : "?");

        var first = true;
        foreach (var (key, value) in query)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (!first)
            {
                builder.Append('&');
            }

            builder.Append(Uri.EscapeDataString(key));
            builder.Append('=');
            builder.Append(Uri.EscapeDataString(value));
            first = false;
        }

        return new Uri(builder.ToString(), UriKind.Absolute);
    }

    private sealed record DiscoveryDocument(string AuthorizationEndpoint, string TokenEndpoint, string Issuer);

    private sealed record TokenResponse(string AccessToken, string? RefreshToken, string? IdToken, int ExpiresIn);

    private static DiscoveryDocument NormalizeDiscovery(string authority, DiscoveryDocument discovery)
    {
        if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri))
        {
            return discovery;
        }

        if (!Uri.TryCreate(discovery.AuthorizationEndpoint, UriKind.Absolute, out var authorizeUri))
        {
            return discovery;
        }

        if (string.Equals(authorizeUri.Host, authorityUri.Host, StringComparison.OrdinalIgnoreCase))
        {
            return discovery;
        }

        var baseUri = authorityUri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        var normalizeAuthorize = $"{baseUri}/connect/authorize";
        var normalizeToken = $"{baseUri}/connect/token";
        var normalizeIssuer = authorityUri.ToString().TrimEnd('/');

        return discovery with
        {
            AuthorizationEndpoint = normalizeAuthorize,
            TokenEndpoint = normalizeToken,
            Issuer = normalizeIssuer
        };
    }
}
