#if UMBRACO_17
using Umbraco.Cms.Api.Management.OpenApi;

namespace Shorthand.UmbracoAnalytics.Api;

internal sealed class AnalyticsSecurityRequirementsOperationFilter : BackOfficeSecurityRequirementsOperationFilterBase {
    protected override string ApiName => AnalyticsController.ApiName;
}
#endif
