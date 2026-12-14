using Microsoft.AspNetCore.Http;

namespace Shorthand.UmbracoAnalytics.Collection;

public interface IClientIpResolver {
    string? GetClientIp(HttpContext httpContext);
}
