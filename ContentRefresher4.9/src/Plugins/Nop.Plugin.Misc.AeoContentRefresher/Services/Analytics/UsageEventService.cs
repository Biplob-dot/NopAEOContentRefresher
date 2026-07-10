using Nop.Data;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

/// <summary>▲ v3 ADDITION</summary>
public class UsageEventService : IUsageEventService
{
    private readonly IRepository<UsageEvent> _repo;

    public UsageEventService(IRepository<UsageEvent> repo)
    {
        _repo = repo;
    }

    public async Task RecordAsync(int runId, string provider, string model,
        int inputTokens, int outputTokens, decimal costUsd)
    {
        await _repo.InsertAsync(new UsageEvent
        {
            RunId            = runId,
            Provider         = provider,
            Model            = model,
            InputTokens      = inputTokens,
            OutputTokens     = outputTokens,
            EstimatedCostUsd = costUsd,
            OccurredOnUtc    = DateTime.UtcNow
        });
    }

    public async Task<decimal> GetTotalCostAsync(DateTime fromUtc, DateTime toUtc)
    {
        var events = await _repo.GetAllAsync(q =>
            q.Where(e => e.OccurredOnUtc >= fromUtc && e.OccurredOnUtc <= toUtc));
        return events.Sum(e => e.EstimatedCostUsd);
    }

    public Task<decimal> GetTodaySpendAsync() =>
        GetTotalCostAsync(DateTime.UtcNow.Date, DateTime.UtcNow);

    public async Task<decimal> GetRunCostAsync(int runId)
    {
        if (runId <= 0)
            return 0;

        var events = await _repo.GetAllAsync(q => q.Where(e => e.RunId == runId));
        return events.Sum(e => e.EstimatedCostUsd);
    }

    public async Task<IList<UsageEvent>> GetRecentAsync(int days = 30)
    {
        var since = DateTime.UtcNow.AddDays(-days);
        return await _repo.GetAllAsync(q =>
            q.Where(e => e.OccurredOnUtc >= since).OrderByDescending(e => e.OccurredOnUtc));
    }
}
