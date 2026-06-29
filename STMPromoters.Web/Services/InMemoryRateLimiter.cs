using System.Collections.Concurrent;

namespace STMPromoters.Web.Services;

public class InMemoryRateLimiter
{
    private readonly ConcurrentDictionary<string, RateWindow> _windows = new();

    public bool Allow(string key, int limit, TimeSpan window)
    {
        var now = DateTime.UtcNow;
        var state = _windows.AddOrUpdate(key,
            _ => new RateWindow(now.Add(window), 1),
            (_, existing) => existing.ExpiresAt <= now
                ? new RateWindow(now.Add(window), 1)
                : existing with { Count = existing.Count + 1 });

        return state.Count <= limit;
    }

    private sealed record RateWindow(DateTime ExpiresAt, int Count);
}
