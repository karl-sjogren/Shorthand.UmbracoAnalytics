using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class ClientIpResolver : IClientIpResolver {
    private readonly IOptions<UmbracoAnalyticsOptions> _options;

    public ClientIpResolver(IOptions<UmbracoAnalyticsOptions> options) {
        _options = options;
    }

    public string? GetClientIp(HttpContext httpContext) {
        foreach(var headerName in _options.Value.GetClientIpHeaders()) {
            var headerValue = httpContext.Request.Headers[headerName].ToString();
            if(TryParseFirstAddress(headerValue, out var address)) {
                return address;
            }
        }

        var remoteAddress = httpContext.Connection.RemoteIpAddress;
        return remoteAddress is null ? null : Normalize(remoteAddress);
    }

    // Proxies append to X-Forwarded-For, so the first entry is the original client
    internal static bool TryParseFirstAddress(string headerValue, [NotNullWhen(true)] out string? address) {
        address = null;

        if(string.IsNullOrWhiteSpace(headerValue)) {
            return false;
        }

        var first = headerValue.Split(',', 2)[0].Trim();
        if(IPAddress.TryParse(first, out var ipAddress) || (IPEndPoint.TryParse(first, out var endPoint) && (ipAddress = endPoint.Address) is not null)) {
            address = Normalize(ipAddress);
            return true;
        }

        return false;
    }

    private static string Normalize(IPAddress address) =>
        (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
}
