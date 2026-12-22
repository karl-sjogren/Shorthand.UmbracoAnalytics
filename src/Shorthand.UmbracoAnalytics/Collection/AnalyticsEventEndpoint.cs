using System.Buffers;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class AnalyticsEventEndpoint : IDisposable {
    internal const int MaxBodyLength = 2048;
    internal const int MaxPathLength = 512;
    internal const int MaxEventsPerMinute = 60;

    private readonly IAnalyticsEventQueue _queue;
    private readonly IClientIpResolver _clientIpResolver;
    private readonly IDailySaltProvider _saltProvider;
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly PartitionedRateLimiter<long> _rateLimiter;

    public AnalyticsEventEndpoint(
            IAnalyticsEventQueue queue,
            IClientIpResolver clientIpResolver,
            IDailySaltProvider saltProvider,
            IOptions<UmbracoAnalyticsOptions> options,
            TimeProvider timeProvider) {
        _queue = queue;
        _clientIpResolver = clientIpResolver;
        _saltProvider = saltProvider;
        _options = options;
        _timeProvider = timeProvider;
        _rateLimiter = PartitionedRateLimiter.Create<long, long>(visitorHash => RateLimitPartition.GetFixedWindowLimiter(
            visitorHash,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = MaxEventsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    }

    public async Task<IResult> HandleAsync(HttpContext httpContext, CancellationToken cancellationToken) {
        var options = _options.Value;
        if(!options.Enabled) {
            return Results.NotFound();
        }

        var request = httpContext.Request;
        if(!IsSameOrigin(request)) {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var userAgent = request.Headers.UserAgent.ToString();
        if(BotDetector.IsBot(userAgent)) {
            return Results.NoContent();
        }

        // The body is parsed straight from pooled UTF-8 bytes, so a request allocates little more than the parsed event
        var buffer = ArrayPool<byte>.Shared.Rent(MaxBodyLength + 1);
        AnalyticsEventRequest? eventRequest;
        try {
            var length = await ReadBodyAsync(request, buffer, cancellationToken);
            if(length is null) {
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            eventRequest = Deserialize(buffer.AsSpan(0, length.Value));
        } finally {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        if(eventRequest is null || !TryGetEventType(eventRequest, out var eventType) || !IsValidPath(eventRequest.Path)) {
            return Results.BadRequest();
        }

        if(eventType == AnalyticsEventType.Engagement && eventRequest.EngagedMs is not > 0) {
            return Results.BadRequest();
        }

        var host = request.Host.Host;
        var clientIp = _clientIpResolver.GetClientIp(httpContext) ?? string.Empty;
        var salts = await _saltProvider.GetSaltsAsync(cancellationToken);
        var visitorHash = VisitorHasher.ComputeHash(salts.Current, host, clientIp, userAgent);

        using var lease = _rateLimiter.AttemptAcquire(visitorHash);
        if(!lease.IsAcquired) {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var classification = UserAgentClassifier.Classify(userAgent);

        _queue.TryEnqueue(new AnalyticsEvent {
            Type = eventType,
            Timestamp = _timeProvider.GetUtcNow(),
            Day = salts.Day,
            VisitorHash = visitorHash,
            PreviousDayVisitorHash = salts.Previous is null ? null : VisitorHasher.ComputeHash(salts.Previous, host, clientIp, userAgent),
            Path = eventRequest.Path!,
            ContentKey = Guid.TryParse(eventRequest.ContentKey, out var contentKey) ? contentKey : null,
            StatusCode = IsValidStatusCode(eventRequest.StatusCode) ? eventRequest.StatusCode : null,
            ReferrerSource = ReferrerNormalizer.GetSource(eventRequest.Referrer, eventRequest.UtmSource, host),
            Country = GetCountry(request, options.CountryHeader),
            Device = classification.Device,
            Browser = classification.Browser,
            OperatingSystem = classification.OperatingSystem,
            EngagedMilliseconds = eventRequest.EngagedMs ?? 0
        });

        return Results.Accepted();
    }

    public void Dispose() =>
        _rateLimiter.Dispose();

    // Browsers send Origin with POST requests, Referer is checked when a privacy setting strips it
    internal static bool IsSameOrigin(HttpRequest request) {
        var origin = request.Headers.Origin.ToString();
        if(string.IsNullOrEmpty(origin)) {
            origin = request.Headers.Referer.ToString();
        }

        if(string.IsNullOrEmpty(origin)) {
            return true;
        }

        return Uri.TryCreate(origin, UriKind.Absolute, out var originUri)
            && string.Equals(originUri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }

    internal static string? GetCountry(HttpRequest request, string? countryHeader) {
        if(string.IsNullOrWhiteSpace(countryHeader)) {
            return null;
        }

        var country = request.Headers[countryHeader].ToString().Trim().ToUpperInvariant();

        // Cloudflare uses XX for unknown and T1 for Tor
        if(country.Length != 2 || country is "XX" or "T1" || !country.All(char.IsAsciiLetter)) {
            return null;
        }

        return country;
    }

    internal static bool IsValidPath([NotNullWhen(true)] string? path) =>
        !string.IsNullOrWhiteSpace(path)
        && path.Length <= MaxPathLength
        && path.StartsWith('/', StringComparison.Ordinal)
        && !path.Contains('?', StringComparison.Ordinal)
        && !path.Contains('#', StringComparison.Ordinal);

    internal static bool IsValidStatusCode(int? statusCode) =>
        statusCode is >= 100 and <= 599;

    // Returns the number of bytes read, or null when the body is larger than MaxBodyLength
    private static async Task<int?> ReadBodyAsync(HttpRequest request, byte[] buffer, CancellationToken cancellationToken) {
        if(request.ContentLength > MaxBodyLength) {
            return null;
        }

        // Reading one byte past the limit tells a body of exactly MaxBodyLength apart from a larger one
        var length = await request.Body.ReadAtLeastAsync(buffer.AsMemory(0, MaxBodyLength + 1), MaxBodyLength + 1, throwOnEndOfStream: false, cancellationToken);

        return length > MaxBodyLength ? null : length;
    }

    private static AnalyticsEventRequest? Deserialize(ReadOnlySpan<byte> body) {
        try {
            return JsonSerializer.Deserialize(body, AnalyticsJsonSerializerContext.Default.AnalyticsEventRequest);
        } catch(JsonException) {
            return null;
        }
    }

    private static bool TryGetEventType(AnalyticsEventRequest request, out AnalyticsEventType eventType) {
        eventType = request.Type switch {
            "pageview" => AnalyticsEventType.Pageview,
            "engagement" => AnalyticsEventType.Engagement,
            _ => (AnalyticsEventType)(-1)
        };

        return Enum.IsDefined(eventType);
    }
}
