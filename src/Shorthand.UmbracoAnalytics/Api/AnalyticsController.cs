using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shorthand.UmbracoAnalytics.Reporting;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Web.Common.Authorization;

namespace Shorthand.UmbracoAnalytics.Api;

[ApiVersion("1.0")]
[VersionedApiBackOfficeRoute(ApiName)]
[ApiExplorerSettings(GroupName = "Analytics")]
[MapToApi(ApiName)]
[Authorize(Policy = AuthorizationPolicies.SectionAccessContent)]
public class AnalyticsController : ManagementApiControllerBase {
    public const string ApiName = "shorthand-umbraco-analytics";

    internal const int MaxRangeDays = 3660;
    internal const int MaxHourlyRangeDays = 7;
    internal const int DefaultLimit = 10;
    internal const int MaxLimit = 100;
    internal const int MaxSearchLength = 200;

    private readonly IAnalyticsQueryService _queryService;

    public AnalyticsController(IAnalyticsQueryService queryService) {
        _queryService = queryService;
    }

    [HttpGet("summary")]
    [ProducesResponseType<AnalyticsSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSummaryAsync([FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? contentKey, CancellationToken cancellationToken) {
        if(ValidateRange(from, to) is { } error) {
            return error;
        }

        return Ok(await _queryService.GetSummaryAsync(new AnalyticsQuery(from, to, contentKey), cancellationToken));
    }

    [HttpGet("visitor-totals")]
    [ProducesResponseType<AnalyticsVisitorTotals>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVisitorTotalsAsync([FromQuery] Guid? contentKey, CancellationToken cancellationToken) =>
        Ok(await _queryService.GetVisitorTotalsAsync(contentKey, cancellationToken));

    [HttpGet("timeseries")]
    [ProducesResponseType<IReadOnlyList<AnalyticsTimeseriesPoint>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTimeseriesAsync(
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            [FromQuery] Guid? contentKey,
            [FromQuery] AnalyticsInterval? interval,
            CancellationToken cancellationToken) {
        if(ValidateRange(from, to) is { } error) {
            return error;
        }

        var query = new AnalyticsQuery(from, to, contentKey);
        var effectiveInterval = interval ?? GetDefaultInterval(query);

        if(effectiveInterval == AnalyticsInterval.Hour && query.Days > MaxHourlyRangeDays) {
            return BadRequestProblem($"Hourly data is only available for ranges of up to {MaxHourlyRangeDays} days.");
        }

        return Ok(await _queryService.GetTimeseriesAsync(query, effectiveInterval, cancellationToken));
    }

    [HttpGet("pages")]
    [ProducesResponseType<IReadOnlyList<AnalyticsTopPage>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTopPagesAsync(
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            [FromQuery] int? limit,
            [FromQuery] int? offset,
            [FromQuery] string? search,
            CancellationToken cancellationToken) {
        if((ValidateRange(from, to) ?? ValidateList(limit, offset, search)) is { } error) {
            return error;
        }

        return Ok(await _queryService.GetTopPagesAsync(new AnalyticsQuery(from, to), CreateListRequest(limit, offset, search), cancellationToken));
    }

    [HttpGet("status-codes")]
    [ProducesResponseType<IReadOnlyList<AnalyticsStatusCodeItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetStatusCodesAsync([FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? contentKey, CancellationToken cancellationToken) {
        if(ValidateRange(from, to) is { } error) {
            return error;
        }

        return Ok(await _queryService.GetStatusCodesAsync(new AnalyticsQuery(from, to, contentKey), cancellationToken));
    }

    [HttpGet("error-pages")]
    [ProducesResponseType<IReadOnlyList<AnalyticsErrorPage>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetErrorPagesAsync(
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            [FromQuery] Guid? contentKey,
            [FromQuery] int? limit,
            [FromQuery] int? offset,
            [FromQuery] string? search,
            CancellationToken cancellationToken) {
        if((ValidateRange(from, to) ?? ValidateList(limit, offset, search)) is { } error) {
            return error;
        }

        return Ok(await _queryService.GetErrorPagesAsync(new AnalyticsQuery(from, to, contentKey), CreateListRequest(limit, offset, search), cancellationToken));
    }

    [HttpGet("breakdown")]
    [ProducesResponseType<IReadOnlyList<AnalyticsBreakdownItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBreakdownAsync(
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            [FromQuery] AnalyticsDimension dimension,
            [FromQuery] Guid? contentKey,
            [FromQuery] int? limit,
            [FromQuery] int? offset,
            [FromQuery] string? search,
            CancellationToken cancellationToken) {
        if((ValidateRange(from, to) ?? ValidateList(limit, offset, search)) is { } error) {
            return error;
        }

        return Ok(await _queryService.GetBreakdownAsync(new AnalyticsQuery(from, to, contentKey), dimension, CreateListRequest(limit, offset, search), cancellationToken));
    }

    [HttpGet("current-visitors")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentVisitorsAsync(CancellationToken cancellationToken) =>
        Ok(await _queryService.GetCurrentVisitorsAsync(cancellationToken));

    internal static AnalyticsInterval GetDefaultInterval(AnalyticsQuery query) =>
        query.Days switch {
            1 => AnalyticsInterval.Hour,
            > 92 => AnalyticsInterval.Month,
            _ => AnalyticsInterval.Day
        };

    private BadRequestObjectResult? ValidateRange(DateOnly from, DateOnly to) {
        if(to < from) {
            return BadRequestProblem("The end of the range must not be before the start.");
        }

        if(to.DayNumber - from.DayNumber + 1 > MaxRangeDays) {
            return BadRequestProblem($"The range must not be longer than {MaxRangeDays} days.");
        }

        return null;
    }

    private static AnalyticsListRequest CreateListRequest(int? limit, int? offset, string? search) =>
        new(limit ?? DefaultLimit, offset ?? 0, string.IsNullOrWhiteSpace(search) ? null : search.Trim());

    private BadRequestObjectResult? ValidateList(int? limit, int? offset, string? search) {
        if(limit is < 1 or > MaxLimit) {
            return BadRequestProblem($"The limit must be between 1 and {MaxLimit}.");
        }

        if(offset is < 0) {
            return BadRequestProblem("The offset must not be negative.");
        }

        if(search?.Length > MaxSearchLength) {
            return BadRequestProblem($"The search must not be longer than {MaxSearchLength} characters.");
        }

        return null;
    }

    private BadRequestObjectResult BadRequestProblem(string detail) =>
        BadRequest(new ProblemDetails {
            Title = "Invalid analytics query",
            Detail = detail,
            Status = StatusCodes.Status400BadRequest
        });
}
