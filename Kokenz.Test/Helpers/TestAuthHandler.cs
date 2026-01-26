using System.Security.Claims;
using System.Text.Encodings.Web;
using Kokenz.Web.Modules.Auth.Policies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Helpers;

public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string RoleHeader = "X-Test-Role";
    private const string ProfileTypeHeader = "X-Test-Profile-Type";
    private const string ScopeHeader = "X-Test-Scope";
    private const string ClientIdHeader = "X-Test-ClientId";
    private const string AuthTypeHeader = "X-Test-Auth-Type";
    private const string AuthResultHeader = "X-Test-Auth-Result";
    private const string DefaultScope = "kokenz.api";
    private const string DefaultClientId = "kokenz-app";

    public static readonly Guid TestUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TestProfileId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var resultOverride = ResolveAuthResultOverride();
        if (resultOverride is not null)
        {
            return Task.FromResult(resultOverride);
        }

        var claims = new List<Claim>
        {
            new Claim("sub", TestUserId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, TestUserId.ToString())
        };

        var scope = ResolveScope();
        if (!string.IsNullOrWhiteSpace(scope))
        {
            claims.Add(new Claim("scope", scope));
        }

        var clientId = ResolveClientId();
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            claims.Add(new Claim("client_id", clientId));
        }

        var profileType = ResolveProfileType();
        if (!string.Equals(profileType, "none", StringComparison.OrdinalIgnoreCase))
        {
            var resolvedType = string.Equals(profileType, "child", StringComparison.OrdinalIgnoreCase)
                ? "child"
                : "parent";

            claims.Add(new Claim(AuthClaimTypes.ProfileId, TestProfileId.ToString("N")));
            claims.Add(new Claim(AuthClaimTypes.ProfileType, resolvedType));
        }

        foreach (var role in ResolveRoles())
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, ResolveAuthType());
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private AuthenticateResult? ResolveAuthResultOverride()
    {
        if (!Context.Request.Headers.TryGetValue(AuthResultHeader, out var headerValue))
        {
            return null;
        }

        var value = headerValue.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        if (string.Equals(value, "fail", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Test auth failure.");
        }

        return null;
    }

    private string ResolveAuthType()
    {
        if (!Context.Request.Headers.TryGetValue(AuthTypeHeader, out var headerValue))
        {
            return SchemeName;
        }

        var value = headerValue.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return SchemeName;
        }

        if (string.Equals(value, "cookie", StringComparison.OrdinalIgnoreCase))
        {
            return IdentityConstants.ApplicationScheme;
        }

        return value.Trim();
    }

    private string ResolveClientId()
    {
        if (!Context.Request.Headers.TryGetValue(ClientIdHeader, out var headerValue))
        {
            return DefaultClientId;
        }

        var value = headerValue.ToString();
        if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(value) ? DefaultClientId : value.Trim();
    }

    private string ResolveScope()
    {
        if (!Context.Request.Headers.TryGetValue(ScopeHeader, out var headerValue))
        {
            return DefaultScope;
        }

        var value = headerValue.ToString();
        if (string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(value) ? DefaultScope : value.Trim();
    }

    private string? ResolveProfileType()
    {
        if (!Context.Request.Headers.TryGetValue(ProfileTypeHeader, out var headerValue))
        {
            return null;
        }

        var value = headerValue.ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private IReadOnlyCollection<string> ResolveRoles()
    {
        if (!Context.Request.Headers.TryGetValue(RoleHeader, out var headerValue))
        {
            return Array.Empty<string>();
        }

        var value = headerValue.ToString();
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, "none", StringComparison.OrdinalIgnoreCase))
        {
            return Array.Empty<string>();
        }

        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
