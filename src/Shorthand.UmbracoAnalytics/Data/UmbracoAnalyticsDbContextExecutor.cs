using Umbraco.Cms.Persistence.EFCore.Scoping;

namespace Shorthand.UmbracoAnalytics.Data;

internal sealed class UmbracoAnalyticsDbContextExecutor : IAnalyticsDbContextExecutor {
    private readonly IEFCoreScopeProvider<AnalyticsDbContext> _scopeProvider;

    public UmbracoAnalyticsDbContextExecutor(IEFCoreScopeProvider<AnalyticsDbContext> scopeProvider) {
        _scopeProvider = scopeProvider;
    }

    public async Task<T> ExecuteAsync<T>(Func<AnalyticsDbContext, Task<T>> action, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();

        using var scope = _scopeProvider.CreateScope();
        var result = await scope.ExecuteWithContextAsync(action);
        scope.Complete();

        return result;
    }

    public async Task ExecuteAsync(Func<AnalyticsDbContext, Task> action, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();

        using var scope = _scopeProvider.CreateScope();
        await scope.ExecuteWithContextAsync<object>(action);
        scope.Complete();
    }
}
