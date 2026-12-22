using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.TagHelpers;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;

namespace Shorthand.UmbracoAnalytics.Tests.TagHelpers;

public class AnalyticsScriptTagHelperTests {
    private readonly IUmbracoContextAccessor _umbracoContextAccessor = A.Fake<IUmbracoContextAccessor>();
    private readonly IUmbracoContext _umbracoContext = A.Fake<IUmbracoContext>();
    private readonly ITrackerScriptProvider _scriptProvider = A.Fake<ITrackerScriptProvider>();
    private readonly UmbracoAnalyticsOptions _options = new();

    public AnalyticsScriptTagHelperTests() {
        IUmbracoContext? umbracoContext = null;
        A.CallTo(() => _umbracoContextAccessor.TryGetUmbracoContext(out umbracoContext))
            .Returns(true)
            .AssignsOutAndRefParameters(_umbracoContext);

        A.CallTo(() => _scriptProvider.GetScript()).Returns(new TrackerScript(new byte[] { 1 }, "0123456789abcdef"));
    }

    [Fact]
    public void Process_CurrentPage_RendersScriptWithContentKey() {
        // Arrange
        var contentKey = Guid.NewGuid();
        SetCurrentPage(contentKey);
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.TagName.ShouldBe("script");
        output.TagMode.ShouldBe(TagMode.StartTagAndEndTag);
        output.Attributes["src"].Value.ShouldBe("/_sua/s.js?v=0123456789abcdef");
        output.Attributes["data-endpoint"].Value.ShouldBe("/_sua/e");
        output.Attributes["data-content-key"].Value.ShouldBe(contentKey.ToString("D"));
        output.Attributes.ContainsName("defer").ShouldBeTrue();
        output.Attributes.ContainsName("nonce").ShouldBeFalse();
    }

    [Theory]
    [InlineData(200, "200")]
    [InlineData(404, "404")]
    [InlineData(500, "500")]
    public void Process_ResponseStatusCode_AddsStatusCodeAttribute(int statusCode, string expected) {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Response.StatusCode = statusCode;
        var tagHelper = CreateTagHelper();
        tagHelper.ViewContext = new ViewContext { HttpContext = httpContext };
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.Attributes["data-status-code"].Value.ShouldBe(expected);
    }

    [Fact]
    public void Process_NoViewContext_RendersScriptWithoutStatusCode() {
        // Arrange
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.TagName.ShouldBe("script");
        output.Attributes.ContainsName("data-status-code").ShouldBeFalse();
    }

    [Fact]
    public void Process_Nonce_AddsNonceAttribute() {
        // Arrange
        var tagHelper = CreateTagHelper();
        tagHelper.Nonce = "abc123";
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.Attributes["nonce"].Value.ShouldBe("abc123");
    }

    [Fact]
    public void Process_CustomEndpointBasePath_UsesItForBothUrls() {
        // Arrange
        _options.EndpointBasePath = "/_stats";
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.Attributes["src"].Value.ShouldBe("/_stats/s.js?v=0123456789abcdef");
        output.Attributes["data-endpoint"].Value.ShouldBe("/_stats/e");
    }

    [Fact]
    public void Process_ScriptMissing_RendersUnversionedScriptUrl() {
        // Arrange
        A.CallTo(() => _scriptProvider.GetScript()).Returns(null);
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.Attributes["src"].Value.ShouldBe("/_sua/s.js");
    }

    [Fact]
    public void Process_NoPublishedContent_RendersScriptWithoutContentKey() {
        // Arrange
        A.CallTo(() => _umbracoContext.PublishedRequest).Returns(null);
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.TagName.ShouldBe("script");
        output.Attributes.ContainsName("data-content-key").ShouldBeFalse();
    }

    [Fact]
    public void Process_Disabled_SuppressesOutput() {
        // Arrange
        _options.Enabled = false;
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.TagName.ShouldBeNull();
    }

    [Fact]
    public void Process_PreviewMode_SuppressesOutput() {
        // Arrange
        A.CallTo(() => _umbracoContext.InPreviewMode).Returns(true);
        var tagHelper = CreateTagHelper();
        var output = CreateOutput();

        // Act
        tagHelper.Process(CreateContext(), output);

        // Assert
        output.TagName.ShouldBeNull();
    }

    private void SetCurrentPage(Guid contentKey) {
        var content = A.Fake<IPublishedContent>();
        A.CallTo(() => content.Key).Returns(contentKey);
        var publishedRequest = A.Fake<IPublishedRequest>();
        A.CallTo(() => publishedRequest.PublishedContent).Returns(content);
        A.CallTo(() => _umbracoContext.PublishedRequest).Returns(publishedRequest);
    }

    private AnalyticsScriptTagHelper CreateTagHelper() =>
        new(Options.Create(_options), _umbracoContextAccessor, _scriptProvider);

    private static TagHelperContext CreateContext() =>
        new("umbraco-analytics-script", [], new Dictionary<object, object>(), Guid.NewGuid().ToString("N"));

    private static TagHelperOutput CreateOutput() =>
        new("umbraco-analytics-script", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
}
