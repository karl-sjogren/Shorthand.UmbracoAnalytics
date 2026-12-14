using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Extensions;

public static partial class IEndpointRouteBuilderExtensions {
    extension(IEndpointRouteBuilder endpoints) {
        /// <summary>
        /// Maps the tracker script and event endpoints below the configured base path.
        /// Called automatically through an Umbraco pipeline filter.
        /// </summary>
        public IEndpointRouteBuilder MapUmbracoAnalytics() {
            var options = endpoints.ServiceProvider.GetRequiredService<IOptions<UmbracoAnalyticsOptions>>().Value;

            var group = endpoints
                .MapGroup(options.EndpointBasePath)
                .ExcludeFromDescription();

            group.MapGet("/s.js", (TrackerScriptEndpoint endpoint, HttpContext httpContext) => endpoint.Handle(httpContext));
            group.MapPost("/e", (AnalyticsEventEndpoint endpoint, HttpContext httpContext, CancellationToken cancellationToken) => endpoint.HandleAsync(httpContext, cancellationToken));

            return endpoints;
        }
    }
}
