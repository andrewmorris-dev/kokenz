using Kokenz.Shared.Services;
using Microsoft.Extensions.Configuration;

namespace Kokenz.Services;

public sealed class AspireAppAuthorityResolver(IConfiguration configuration) : IAppAuthorityResolver
{
    public string? ResolveAuthority() => ResolveAuthority(configuration);

    public static string? ResolveAuthority(IConfiguration configuration)
    {
        var discovered = configuration["services:kokenz-web:https:0"]
                         ?? configuration["services:kokenz-web:https"]
                         ?? configuration["KOKENZ_WEB_HTTPS"];

        if (!string.IsNullOrWhiteSpace(discovered))
        {
            return Normalize(discovered);
        }

        var configured = configuration["Auth:Authority"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Normalize(configured);
        }

        return null;
    }

    private static string Normalize(string value)
        => value.Trim().TrimEnd('/');
}
