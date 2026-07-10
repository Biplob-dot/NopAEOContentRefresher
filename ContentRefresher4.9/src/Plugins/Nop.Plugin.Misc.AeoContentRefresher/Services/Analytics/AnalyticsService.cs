using Nop.Data;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

public class AnalyticsService : IAnalyticsService
{
    private readonly IRepository<RefreshRun> _runRepository;
    private readonly IRepository<RefreshFlag> _flagRepository;
    private const decimal EstimatedCostPerFlag = 0.005m;
    private const int DaysForTrend = 90;

    public AnalyticsService(IRepository<RefreshRun> runRepository,
        IRepository<RefreshFlag> flagRepository)
    {
        _runRepository = runRepository;
        _flagRepository = flagRepository;
    }

    public async Task<DashboardStatsModel> GetDashboardStatsAsync(int? storeId = null)
    {
        var query = _runRepository.Table;
        if (storeId.HasValue)
            query = query.Where(r => r.CreatedOnUtc > DateTime.UtcNow.AddDays(-30)); // 30-day window for dashboard

        var runs = await query.OrderByDescending(r => r.CreatedOnUtc).ToListAsync();
        var flags = await _flagRepository.Table.ToListAsync();

        var stats = new DashboardStatsModel
        {
            TotalScans = runs.Count,
            TotalFlagsDetected = runs.Sum(r => r.FlagsCount),
            TotalAccepted = runs.Sum(r => acceptedCount(r)),
            TotalRejected = runs.Sum(r => rejectedCount(r))
        };

        stats.LastScanDate = runs.Any() ? runs.Min(r => r.CreatedOnUtc) : default;
        stats.LastPublishDate = runs.Any() ? runs.Where(r => r.Status != "Pending" && r.Status != "Failed").Min(r => r.CompletedOnUtc ?? r.CreatedOnUtc) : default;

        return stats;
    }

    public async Task<CategoryBreakdownModel> GetCategoryBreakdownAsync(int? storeId = null)
    {
        var flags = await _flagRepository.Table
            .Join(_runRepository.Table, f => f.RunId, r => r.Id, (f, r) => new { f, r })
            .Where(x => x.r.Status != "Failed" && x.r.Status != "Pending")
            .Select(x => new { x.f.Category, x.f.CategoryLabel })
            .ToListAsync();

        var categoryGroups = flags
            .GroupBy(f => f.Category)
            .Select(g => new CategoryStat
            {
                Category = g.Key,
                Label = g.First().CategoryLabel ?? g.Key,
                Count = g.Count()
            })
            .OrderByDescending(c => c.Count)
            .ToList();

        var totalFlags = categoryGroups.Sum(c => c.Count);
        foreach (var cat in categoryGroups)
            cat.TotalFlags = totalFlags;

        return new CategoryBreakdownModel { Categories = categoryGroups };
    }

    public async Task<ProviderStatsModel> GetProviderStatsAsync(int? storeId = null)
    {
        var runs = await _runRepository.Table.Where(r => r.Status != "Failed").ToListAsync();

        var providerGroups = runs
            .GroupBy(r => r.Provider ?? "Unknown")
            .Select(g => new
            {
                Provider = g.Key,
                TotalRuns = g.Count(),
                TotalFlags = g.Sum(r => r.FlagsCount),
                TotalSaves = g.Sum(r => r.AcceptedCount + r.RejectedCount),
                LastUsed = g.Max(r => r.CreatedOnUtc)
            })
            .OrderByDescending(x => x.TotalFlags)
            .ToList();

        var stats = new ProviderStatsModel
        {
            Providers = providerGroups.Select(p => new ProviderStat
            {
                Provider = p.Provider,
                TotalRuns = p.TotalRuns,
                TotalFlags = p.TotalFlags,
                TotalSaves = p.TotalSaves,
                CostEstimate = (double)(p.TotalFlags * EstimatedCostPerFlag),
                ItemsPerRun = p.TotalRuns > 0 ? (int)Math.Round((double)p.TotalFlags / p.TotalRuns) : 0,
                LastUsed = p.LastUsed
            }).ToList()
        };

        return stats;
    }

    public async Task<TrendModel> GetTrendAsync(DateTime? fromDate, DateTime? toDate, int? storeId = null)
    {
        var end = toDate ?? DateTime.UtcNow;
        var start = fromDate ?? end.AddDays(-DaysForTrend);

        var runs = await _runRepository.Table
            .Where(r => r.CreatedOnUtc >= start && r.CreatedOnUtc <= end)
            .OrderBy(r => r.CreatedOnUtc)
            .ToListAsync();

        var trend = new List<TrendPoint>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            var dayRuns = runs.Where(r => r.CreatedOnUtc.Date == date.Date).ToList();
            var dayFlags = dayRuns.Sum(r => acceptedCount(r) + rejectedCount(r));

            trend.Add(new TrendPoint
            {
                Date = date,
                NewFlags = dayFlags,
                Accepted = dayRuns.Sum(r => acceptedCount(r)),
                Rejected = dayRuns.Sum(r => rejectedCount(r)),
                Published = dayRuns.Count(r => r.Status == "Completed" || r.Status == "AutoApplied")
            });
        }

        return new TrendModel { Points = trend };
    }

    private static int acceptedCount(RefreshRun r) =>
        int.TryParse(r.AcceptedCount.ToString(), out var ac) ? ac : 0;

    private static int rejectedCount(RefreshRun r) =>
        int.TryParse(r.RejectedCount.ToString(), out var rc) ? rc : 0;
}
