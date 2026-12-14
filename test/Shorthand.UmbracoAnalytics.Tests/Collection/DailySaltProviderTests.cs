using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public sealed class DailySaltProviderTests : IDisposable {
    private readonly SqliteAnalyticsDbContextExecutor _database = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task GetSaltsAsync_NoSaltForToday_CreatesAndStoresOneAsync() {
        // Arrange
        using var provider = CreateProvider();

        // Act
        var salts = await provider.GetSaltsAsync(TestCancellationToken);

        // Assert
        salts.Day.ShouldBe(new DateOnly(2026, 12, 13));
        salts.Current.Length.ShouldBe(DailySaltProvider.SaltLength);
        salts.Previous.ShouldBeNull();

        await using var context = _database.CreateContext();
        var stored = context.Salts.Single();
        stored.Day.ShouldBe(salts.Day);
        stored.Value.ShouldBe(salts.Current);
    }

    [Fact]
    public async Task GetSaltsAsync_SameDay_ReturnsSameSaltAsync() {
        // Arrange
        using var provider = CreateProvider();
        var first = await provider.GetSaltsAsync(TestCancellationToken);
        _timeProvider.Advance(TimeSpan.FromHours(6));

        // Act
        var second = await provider.GetSaltsAsync(TestCancellationToken);

        // Assert
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public async Task GetSaltsAsync_NextDay_RotatesAndKeepsPreviousAsync() {
        // Arrange
        using var provider = CreateProvider();
        var first = await provider.GetSaltsAsync(TestCancellationToken);
        _timeProvider.Advance(TimeSpan.FromDays(1));

        // Act
        var second = await provider.GetSaltsAsync(TestCancellationToken);

        // Assert
        second.Day.ShouldBe(new DateOnly(2026, 12, 14));
        second.Current.ShouldNotBe(first.Current);
        second.Previous.ShouldBe(first.Current);
    }

    [Fact]
    public async Task GetSaltsAsync_ExistingSalt_ReusesStoredSaltAsync() {
        // Arrange
        var existing = Enumerable.Repeat((byte)7, DailySaltProvider.SaltLength).ToArray();
        await using(var context = _database.CreateContext()) {
            context.Salts.Add(new AnalyticsSalt { Day = new DateOnly(2026, 12, 13), Value = existing, CreatedAt = _timeProvider.GetUtcNow() });
            await context.SaveChangesAsync(TestCancellationToken);
        }

        using var provider = CreateProvider();

        // Act
        var salts = await provider.GetSaltsAsync(TestCancellationToken);

        // Assert
        salts.Current.ShouldBe(existing);
    }

    [Fact]
    public async Task GetSaltsAsync_TimeZone_RotatesAtLocalMidnightAsync() {
        // Arrange
        // 23:30 UTC on December 13 is already December 14 in Stockholm
        _timeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 13, 23, 30, 0, TimeSpan.Zero));
        using var provider = CreateProvider("Europe/Stockholm");

        // Act
        var salts = await provider.GetSaltsAsync(TestCancellationToken);

        // Assert
        salts.Day.ShouldBe(new DateOnly(2026, 12, 14));
    }

    [Fact]
    public async Task GetSaltsAsync_SaltCreatedByAnotherInstance_UsesSameSaltAsync() {
        // Arrange
        using var first = CreateProvider();
        using var second = CreateProvider();

        // Act
        var firstSalts = await first.GetSaltsAsync(TestCancellationToken);
        var secondSalts = await second.GetSaltsAsync(TestCancellationToken);

        // Assert
        secondSalts.Current.ShouldBe(firstSalts.Current);
    }

    [Fact]
    public async Task GetSaltsAsync_ConcurrentCalls_CreateOneSaltAsync() {
        // Arrange
        using var provider = CreateProvider();

        // Act
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => provider.GetSaltsAsync(TestCancellationToken)));

        // Assert
        results.Select(x => Convert.ToHexString(x.Current)).Distinct().ShouldHaveSingleItem();
        await using var context = _database.CreateContext();
        context.Salts.Count().ShouldBe(1);
    }

    public void Dispose() =>
        _database.Dispose();

    private DailySaltProvider CreateProvider(string timeZone = "UTC") =>
        new(
            _database,
            Options.Create(new UmbracoAnalyticsOptions { TimeZone = timeZone }),
            _timeProvider,
            NullLogger<DailySaltProvider>.Instance);
}
