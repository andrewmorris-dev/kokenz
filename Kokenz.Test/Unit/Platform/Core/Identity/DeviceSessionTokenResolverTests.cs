using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using System.Collections;

namespace Kokenz.Test.Unit.Platform.Core.Identity;

public static class DeviceSessionTokenResolverTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ResolveTokenShould
    {
        [Fact]
        public void PreferHeaderOverCookieAndAccessor()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[DeviceSessionToken.Header.Name] = "  header-token  ";
            httpContext.Request.Cookies = new TestCookieCollection(new Dictionary<string, string>
            {
                [DeviceSessionToken.Cookie.Name] = "cookie-token"
            });

            var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
            var accessor = new DeviceSessionTokenAccessor { Token = "accessor-token" };
            var resolver = new DeviceSessionTokenResolver(httpAccessor, accessor);

            resolver.ResolveToken().ShouldBe("header-token");
        }

        [Fact]
        public void PreferCookieOverAccessorWhenHeaderMissing()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Cookies = new TestCookieCollection(new Dictionary<string, string>
            {
                [DeviceSessionToken.Cookie.Name] = "cookie-token"
            });

            var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
            var accessor = new DeviceSessionTokenAccessor { Token = "accessor-token" };
            var resolver = new DeviceSessionTokenResolver(httpAccessor, accessor);

            resolver.ResolveToken().ShouldBe("cookie-token");
        }

        [Fact]
        public void FallBackToAccessorWhenNoHttpContext()
        {
            var httpAccessor = new HttpContextAccessor { HttpContext = null };
            var accessor = new DeviceSessionTokenAccessor { Token = "  accessor-token  " };
            var resolver = new DeviceSessionTokenResolver(httpAccessor, accessor);

            resolver.ResolveToken().ShouldBe("accessor-token");
        }

        [Fact]
        public void ReturnNullWhenAllSourcesBlank()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[DeviceSessionToken.Header.Name] = "   ";
            httpContext.Request.Cookies = new TestCookieCollection(new Dictionary<string, string>());

            var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
            var accessor = new DeviceSessionTokenAccessor { Token = " " };
            var resolver = new DeviceSessionTokenResolver(httpAccessor, accessor);

            resolver.ResolveToken().ShouldBeNull();
        }
    }

    private sealed class TestCookieCollection(IReadOnlyDictionary<string, string> cookies) : IRequestCookieCollection
    {
        private readonly IReadOnlyDictionary<string, string> _cookies = cookies;

        public int Count => _cookies.Count;
        public ICollection<string> Keys => _cookies.Keys.ToArray();

        public string this[string key]
            => _cookies.TryGetValue(key, out var value) ? value : string.Empty;

        public bool ContainsKey(string key) => _cookies.ContainsKey(key);

        public bool TryGetValue(string key, out string value)
            => _cookies.TryGetValue(key, out value!);

        public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
            => _cookies.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
