using Microsoft.AspNetCore.Mvc;
using Shorthand.UmbracoAnalytics.Api;
using Shorthand.UmbracoAnalytics.Reporting;

namespace Shorthand.UmbracoAnalytics.Tests.Api;

public class AnalyticsControllerTests {
    private static readonly DateOnly _from = new(2026, 12, 1);
    private static readonly DateOnly _to = new(2026, 12, 7);

    private readonly IAnalyticsQueryService _queryService = A.Fake<IAnalyticsQueryService>();

    [Fact]
    public async Task GetSummaryAsync_ValidRange_ReturnsSummaryAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        var summary = new AnalyticsSummary(new AnalyticsTotals(1, 2, 3, 0.5, 10, 20), new AnalyticsTotals(0, 0, 0, 0, 0, 0));
        A.CallTo(() => _queryService.GetSummaryAsync(new AnalyticsQuery(_from, _to, contentKey), A<CancellationToken>._)).Returns(summary);

        // Act
        var result = await CreateController().GetSummaryAsync(_from, _to, contentKey, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(summary);
    }

    [Fact]
    public async Task GetSummaryAsync_EndBeforeStart_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetSummaryAsync(_to, _from, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBeOfType<ProblemDetails>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetSummaryAsync_RangeTooLong_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetSummaryAsync(_from, _from.AddDays(AnalyticsController.MaxRangeDays), null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [InlineData(1, AnalyticsInterval.Hour)]
    [InlineData(7, AnalyticsInterval.Day)]
    [InlineData(92, AnalyticsInterval.Day)]
    [InlineData(93, AnalyticsInterval.Month)]
    public async Task GetTimeseriesAsync_NoInterval_PicksIntervalFromRangeAsync(int days, AnalyticsInterval expected) {
        // Arrange
        var to = _from.AddDays(days - 1);

        // Act
        await CreateController().GetTimeseriesAsync(_from, to, null, null, TestCancellationToken);

        // Assert
        A.CallTo(() => _queryService.GetTimeseriesAsync(new AnalyticsQuery(_from, to, null), expected, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task GetTimeseriesAsync_HourlyForLongRange_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetTimeseriesAsync(_from, _from.AddDays(AnalyticsController.MaxHourlyRangeDays), null, AnalyticsInterval.Hour, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetTopPagesAsync_NoLimit_UsesDefaultLimitAsync() {
        // Act
        var result = await CreateController().GetTopPagesAsync(_from, _to, null, null, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
        A.CallTo(() => _queryService.GetTopPagesAsync(new AnalyticsQuery(_from, _to, null), new AnalyticsListRequest(AnalyticsController.DefaultLimit), A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("  blog ", "blog")]
    [InlineData("   ", null)]
    public async Task GetTopPagesAsync_Search_PassesTrimmedSearchAndOffsetAsync(string search, string? expected) {
        // Act
        await CreateController().GetTopPagesAsync(_from, _to, 50, 100, search, TestCancellationToken);

        // Assert
        A.CallTo(() => _queryService.GetTopPagesAsync(new AnalyticsQuery(_from, _to, null), new AnalyticsListRequest(50, 100, expected), A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task GetTopPagesAsync_NegativeOffset_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetTopPagesAsync(_from, _to, null, -1, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetStatusCodesAsync_ValidRange_ReturnsStatusCodesAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        IReadOnlyList<AnalyticsStatusCodeItem> statusCodes = [new AnalyticsStatusCodeItem(404, 1, 2)];
        A.CallTo(() => _queryService.GetStatusCodesAsync(new AnalyticsQuery(_from, _to, contentKey), A<CancellationToken>._)).Returns(statusCodes);

        // Act
        var result = await CreateController().GetStatusCodesAsync(_from, _to, contentKey, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(statusCodes);
    }

    [Fact]
    public async Task GetStatusCodesAsync_EndBeforeStart_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetStatusCodesAsync(_to, _from, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetErrorPagesAsync_ValidQuery_PassesContentKeyAndListAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();

        // Act
        var result = await CreateController().GetErrorPagesAsync(_from, _to, contentKey, 25, 50, " missing ", TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
        A.CallTo(() => _queryService.GetErrorPagesAsync(new AnalyticsQuery(_from, _to, contentKey), new AnalyticsListRequest(25, 50, "missing"), A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task GetErrorPagesAsync_InvalidLimit_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetErrorPagesAsync(_from, _to, null, AnalyticsController.MaxLimit + 1, null, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetBreakdownAsync_SearchTooLong_ReturnsBadRequestAsync() {
        // Act
        var result = await CreateController().GetBreakdownAsync(_from, _to, AnalyticsDimension.Source, null, null, null, new string('a', AnalyticsController.MaxSearchLength + 1), TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task GetTopPagesAsync_InvalidLimit_ReturnsBadRequestAsync(int limit) {
        // Act
        var result = await CreateController().GetTopPagesAsync(_from, _to, limit, null, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
        A.CallTo(_queryService).MustNotHaveHappened();
    }

    [Fact]
    public async Task GetBreakdownAsync_ValidQuery_PassesDimensionAndLimitAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        IReadOnlyList<AnalyticsBreakdownItem> items = [new AnalyticsBreakdownItem("SE", 3, 4)];
        A.CallTo(() => _queryService.GetBreakdownAsync(new AnalyticsQuery(_from, _to, contentKey), AnalyticsDimension.Country, new AnalyticsListRequest(25), A<CancellationToken>._)).Returns(items);

        // Act
        var result = await CreateController().GetBreakdownAsync(_from, _to, AnalyticsDimension.Country, contentKey, 25, null, null, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(items);
    }

    [Fact]
    public async Task GetVisitorTotalsAsync_ContentKey_ReturnsTotalsAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        var totals = new AnalyticsVisitorTotals(1, 5, 12);
        A.CallTo(() => _queryService.GetVisitorTotalsAsync(contentKey, A<CancellationToken>._)).Returns(totals);

        // Act
        var result = await CreateController().GetVisitorTotalsAsync(contentKey, TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(totals);
    }

    [Fact]
    public async Task GetCurrentVisitorsAsync_Always_ReturnsCountAsync() {
        // Arrange
        A.CallTo(() => _queryService.GetCurrentVisitorsAsync(A<CancellationToken>._)).Returns(4);

        // Act
        var result = await CreateController().GetCurrentVisitorsAsync(TestCancellationToken);

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(4);
    }

    private AnalyticsController CreateController() =>
        new(_queryService);
}
