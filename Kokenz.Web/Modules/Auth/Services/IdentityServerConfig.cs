using Duende.IdentityServer.Models;
using DuendeClient = Duende.IdentityServer.Models.Client;
using Kokenz.Web.Modules.Auth.Options;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Provides Duende IdentityServer resource and client configuration based on <see cref="AuthOptions"/>.
/// </summary>
public static class IdentityServerConfig
{
    /// <summary>
    /// Standard identity resources exposed by the server (OpenID, profile, email).
    /// </summary>
    public static IEnumerable<IdentityResource> IdentityResources =>
        [new IdentityResources.OpenId(), new IdentityResources.Profile(), new IdentityResources.Email()];

    /// <summary>
    /// API scopes supported by the Kokenz API.
    /// </summary>
    public static IEnumerable<ApiScope> GetApiScopes(AuthOptions options) =>
        [new ApiScope(options.ApiScope, "Kokenz API")];

    /// <summary>
    /// Builds IdentityServer clients for configured web and app redirect URIs.
    /// </summary>
    public static IEnumerable<DuendeClient> GetClients(AuthOptions options)
    {
        var clients = new List<DuendeClient>();
        var apiScope = options.ApiScope;

        if (HasRedirects(options.WebClient))
        {
            if (string.IsNullOrWhiteSpace(options.WebClient.ClientSecret))
            {
                throw new InvalidOperationException("Auth:WebClient:ClientSecret is required when WebClient redirect URIs are configured.");
            }

            var client = new DuendeClient
            {
                ClientId = options.WebClient.ClientId,
                ClientName = "Kokenz Web",
                AllowedGrantTypes = GrantTypes.Code,
                RequirePkce = true,
                RequireClientSecret = true,
                ClientSecrets = { new Secret(options.WebClient.ClientSecret.Sha256()) },
                RedirectUris = options.WebClient.RedirectUris,
                PostLogoutRedirectUris = options.WebClient.PostLogoutRedirectUris,
                AllowedCorsOrigins = options.WebClient.AllowedCorsOrigins,
                AllowedScopes = { "openid", "profile", "email", "offline_access", apiScope },
                AllowOfflineAccess = true
            };

            ConfigureTokenLifetimes(client);
            clients.Add(client);
        }

        if (HasRedirects(options.AppClient))
        {
            var client = new DuendeClient
            {
                ClientId = options.AppClient.ClientId,
                ClientName = "Kokenz App",
                AllowedGrantTypes = GrantTypes.Code,
                RequirePkce = true,
                RequireClientSecret = false,
                RedirectUris = options.AppClient.RedirectUris,
                PostLogoutRedirectUris = options.AppClient.PostLogoutRedirectUris,
                AllowedCorsOrigins = options.AppClient.AllowedCorsOrigins,
                AllowedScopes = { "openid", "profile", "email", "offline_access", apiScope },
                AllowOfflineAccess = true
            };

            ConfigureTokenLifetimes(client);
            clients.Add(client);
        }

        return clients;
    }

    private static bool HasRedirects(AuthOptions.ClientOptions options)
    {
        return options.RedirectUris is { Length: > 0 };
    }

    private static void ConfigureTokenLifetimes(DuendeClient client)
    {
        client.AccessTokenLifetime = 3600;
        client.RefreshTokenUsage = TokenUsage.OneTimeOnly;
        client.RefreshTokenExpiration = TokenExpiration.Sliding;
        client.SlidingRefreshTokenLifetime = 1296000;
        client.AbsoluteRefreshTokenLifetime = 2592000;
    }
}
