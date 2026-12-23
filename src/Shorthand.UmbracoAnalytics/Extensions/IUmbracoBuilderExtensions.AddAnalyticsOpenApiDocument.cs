using Shorthand.UmbracoAnalytics.Api;
using Umbraco.Cms.Core.DependencyInjection;
#if UMBRACO_17
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
#else
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
#endif

namespace Shorthand.UmbracoAnalytics.Extensions;

public static partial class IUmbracoBuilderExtensions {
    private const string _openApiTitle = "Shorthand Umbraco Analytics";

    extension(IUmbracoBuilder builder) {
        // Umbraco 17 generates its documents with Swashbuckle, later versions with Microsoft.AspNetCore.OpenApi
        internal IUmbracoBuilder AddAnalyticsOpenApiDocument() {
#if UMBRACO_17
            builder.Services.Configure<SwaggerGenOptions>(options => {
                options.SwaggerDoc(AnalyticsController.ApiName, new OpenApiInfo { Title = _openApiTitle, Version = "1.0" });
                options.OperationFilter<AnalyticsSecurityRequirementsOperationFilter>();
            });
#else
            builder.AddBackOfficeOpenApiDocument(AnalyticsController.ApiName, document => document
                .WithTitle(_openApiTitle)
                .WithBackOfficeAuthentication());
#endif

            return builder;
        }
    }
}
