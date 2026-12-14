using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class DailySaltProvider : IDailySaltProvider, IDisposable {
    internal const int SaltLength = 32;

    private readonly IAnalyticsDbContextExecutor _executor;
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DailySaltProvider> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private DailySalts? _cached;

    public DailySaltProvider(
            IAnalyticsDbContextExecutor executor,
            IOptions<UmbracoAnalyticsOptions> options,
            TimeProvider timeProvider,
            ILogger<DailySaltProvider> logger) {
        _executor = executor;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DailySalts> GetSaltsAsync(CancellationToken cancellationToken) {
        var today = _options.Value.GetLocalDay(_timeProvider.GetUtcNow());

        var cached = _cached;
        if(cached?.Day == today) {
            return cached;
        }

        await _lock.WaitAsync(cancellationToken);
        try {
            if(_cached?.Day == today) {
                return _cached;
            }

            _cached = await LoadOrCreateAsync(today, cancellationToken);
            return _cached;
        } finally {
            _lock.Release();
        }
    }

    public void Dispose() =>
        _lock.Dispose();

    private async Task<DailySalts> LoadOrCreateAsync(DateOnly today, CancellationToken cancellationToken) {
        var salts = await LoadSaltsAsync(today, cancellationToken);

        if(!salts.ContainsKey(today)) {
            await TryCreateSaltAsync(today, cancellationToken);
            salts = await LoadSaltsAsync(today, cancellationToken);
        }

        return new DailySalts(
            today,
            salts[today],
            salts.GetValueOrDefault(today.AddDays(-1)));
    }

    private Task<Dictionary<DateOnly, byte[]>> LoadSaltsAsync(DateOnly today, CancellationToken cancellationToken) {
        var yesterday = today.AddDays(-1);

        return _executor.ExecuteAsync(
            context => context
                .Salts
                .AsNoTracking()
                .Where(x => x.Day == today || x.Day == yesterday)
                .ToDictionaryAsync(x => x.Day, x => x.Value, cancellationToken),
            cancellationToken);
    }

    private async Task TryCreateSaltAsync(DateOnly today, CancellationToken cancellationToken) {
        try {
            await _executor.ExecuteAsync(
                async context => {
                    context.Salts.Add(new AnalyticsSalt {
                        Day = today,
                        Value = RandomNumberGenerator.GetBytes(SaltLength),
                        CreatedAt = _timeProvider.GetUtcNow()
                    });

                    await context.SaveChangesAsync(cancellationToken);
                },
                cancellationToken);
        } catch(DbUpdateException ex) {
            // Another instance created the salt first, the caller reloads it
            _logger.LogDebug(ex, "Salt for {Day} was created by another instance.", today);
        }
    }
}
