using Nop.Core;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Content;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public interface IFreshnessDashboardService
{
    Task<FreshnessStatsDto> GetStatsAsync(AeoContentRefresherSettings settings, int storeScope, int storeId, int languageId);

    Task<PriorityMatrixDto> GetPriorityMatrixAsync(AeoContentRefresherSettings settings, int storeId, int languageId);

    Task<IList<ContentCandidateDto>> EnrichCandidatesAsync(
        IList<ContentCandidateDto> candidates,
        AeoContentRefresherSettings settings);

    Task<IList<ContentCandidateDto>> GetAttentionCandidatesAsync(
        AeoContentRefresherSettings settings, int storeId, int languageId);
}

public class FreshnessDashboardService : IFreshnessDashboardService
{
    private readonly IContentRefresherService _contentRefresherService;
    private readonly ContentProviderRegistry _registry;
    private readonly IRefreshRunService _refreshRunService;
    private readonly IUsageEventService _usageEventService;
    private readonly IContentScorerService _contentScorer;
    private readonly IHealthScoreService _healthScoreService;
    private readonly IScanSignalService _scanSignalService;
    private readonly ISnoozeService _snoozeService;
    private readonly IDismissService _dismissService;
    private readonly ICandidateReviewService _candidateReviewService;
    private readonly IScheduleTaskService _scheduleTaskService;

    public FreshnessDashboardService(
        IContentRefresherService contentRefresherService,
        ContentProviderRegistry registry,
        IRefreshRunService refreshRunService,
        IUsageEventService usageEventService,
        IContentScorerService contentScorer,
        IHealthScoreService healthScoreService,
        IScanSignalService scanSignalService,
        ISnoozeService snoozeService,
        IDismissService dismissService,
        ICandidateReviewService candidateReviewService,
        IScheduleTaskService scheduleTaskService)
    {
        _contentRefresherService = contentRefresherService;
        _registry = registry;
        _refreshRunService = refreshRunService;
        _usageEventService = usageEventService;
        _contentScorer = contentScorer;
        _healthScoreService = healthScoreService;
        _scanSignalService = scanSignalService;
        _snoozeService = snoozeService;
        _dismissService = dismissService;
        _candidateReviewService = candidateReviewService;
        _scheduleTaskService = scheduleTaskService;
    }

    public async Task<FreshnessStatsDto> GetStatsAsync(AeoContentRefresherSettings settings, int storeScope, int storeId, int languageId)
    {
        var since30 = DateTime.UtcNow.AddDays(-30);
        var since60 = DateTime.UtcNow.AddDays(-60);
        var analyzed = await AnalyzeCatalogAsync(settings, storeId, languageId, 500);

        var needsAttention = analyzed.Where(a => _healthScoreService.GetBand(a.HealthScore) != "healthy").ToList();
        var critical = needsAttention.Count(a => _healthScoreService.GetBand(a.HealthScore) == "critical");
        var watch = needsAttention.Count - critical;

        var bandCounts = analyzed.GroupBy(a => _healthScoreService.GetBand(a.HealthScore))
            .ToDictionary(g => g.Key, g => g.Count());
        var total = Math.Max(analyzed.Count, 1);
        var healthyPct = (int)Math.Round(100.0 * bandCounts.GetValueOrDefault("healthy") / total);
        var watchPct = (int)Math.Round(100.0 * bandCounts.GetValueOrDefault("watch") / total);
        var criticalPct = (int)Math.Round(100.0 * bandCounts.GetValueOrDefault("critical") / total);

        var avgHealth = analyzed.Count > 0 ? (int)Math.Round(analyzed.Average(a => a.HealthScore)) : 0;

        var runs30 = await _refreshRunService.ListRunsAsync(null, null, since30, null, 0, int.MaxValue);
        var runsPrior = await _refreshRunService.ListRunsAsync(null, null, since60, since30, 0, int.MaxValue);
        var refreshed30 = runs30.Count(r => r.Status is "Completed" or "AutoApplied");
        var refreshedPrior = runsPrior.Count(r => r.Status is "Completed" or "AutoApplied");

        var spend30 = await _usageEventService.GetTotalCostAsync(since30, DateTime.UtcNow);
        var todaySpend = await _usageEventService.GetTodaySpendAsync();
        var inReview = (await _refreshRunService.ListRunsAsync("AwaitingReview", null, null, null, 0, 500)).Count;

        var task = await _scheduleTaskService.GetTaskByTypeAsync(AeoContentRefresherDefaults.ScheduleTaskType);
        int? nextScanSeconds = null;
        if (task?.Enabled == true)
        {
            var last = task.LastStartUtc ?? DateTime.UtcNow;
            var next = last.AddSeconds(task.Seconds);
            nextScanSeconds = Math.Max(0, (int)(next - DateTime.UtcNow).TotalSeconds);
        }

        var lastScan = settings.LastScanCompletedOnUtc;
        var scanStatus = "green";
        if (lastScan == null)
            scanStatus = "amber";
        else if (lastScan < DateTime.UtcNow.AddDays(-7))
            scanStatus = "red";
        else if (lastScan < DateTime.UtcNow.AddHours(-24))
            scanStatus = "amber";

        return new FreshnessStatsDto
        {
            MonitoredCount = analyzed.Count,
            HealthScore = avgHealth,
            HealthBands = new HealthBandsDto { Healthy = healthyPct, Watch = watchPct, Critical = criticalPct },
            HealthTrendPoints = Math.Max(0, avgHealth - 68),
            NeedsAttentionCount = needsAttention.Count,
            CriticalCount = critical,
            WatchCount = watch,
            RefreshedLast30d = refreshed30,
            RefreshedTrendDelta = refreshed30 - refreshedPrior,
            InReviewCount = inReview,
            EstimatedSpendUsd = Math.Round(spend30, 2),
            AvgCostPerRefreshUsd = refreshed30 > 0 ? Math.Round(spend30 / refreshed30, 2) : 0,
            WithinBudget = settings.DailyCostCapUsd <= 0 || todaySpend < settings.DailyCostCapUsd,
            LastScanCompletedOnUtc = lastScan,
            NextScanSeconds = nextScanSeconds,
            ScanStatus = scanStatus
        };
    }

    public async Task<PriorityMatrixDto> GetPriorityMatrixAsync(AeoContentRefresherSettings settings, int storeId, int languageId)
    {
        var analyzed = await AnalyzeCatalogAsync(settings, storeId, languageId, 500);
        var attention = analyzed.Where(a => _healthScoreService.GetBand(a.HealthScore) != "healthy").ToList();

        var maxVisits = Math.Max(attention.DefaultIfEmpty(new ContentCandidateDto()).Max(a => a.MonthlyVisits), 1);
        var points = attention.Select(a =>
        {
            var staleness = Math.Clamp((100 - a.HealthScore) / 100.0, 0, 1);
            var traffic = Math.Clamp(a.MonthlyVisits / (double)maxVisits, 0, 1);
            return new PriorityMatrixPointDto
            {
                EntityType = a.ContentType,
                EntityId = a.EntityId,
                Title = a.Title,
                Url = a.UrlPath,
                HealthScore = a.HealthScore,
                MonthlyVisits = a.MonthlyVisits,
                RevenueImpact = Math.Round(traffic * 0.5 + staleness * 0.5, 2),
                Staleness = Math.Round(staleness, 2),
                FlagsSummary = string.Join(" · ", (a.FlagChips ?? new List<FlagChipDto>()).Take(3).Select(f => f.Text))
            };
        }).ToList();

        var byType = analyzed.GroupBy(a => a.ContentType).Select(g => new MatrixTypeBandDto
        {
            ContentType = g.Key,
            Healthy = g.Count(x => _healthScoreService.GetBand(x.HealthScore) == "healthy"),
            Watch = g.Count(x => _healthScoreService.GetBand(x.HealthScore) == "watch"),
            Critical = g.Count(x => _healthScoreService.GetBand(x.HealthScore) == "critical")
        }).ToList();

        var byAge = new[] { "0-6mo", "6-12mo", "1-2yr", "2yr+" }.Select(bucket => new MatrixAgeBandDto
        {
            Bucket = bucket,
            Healthy = analyzed.Count(a => AgeBucket(a.AgeDays) == bucket && _healthScoreService.GetBand(a.HealthScore) == "healthy"),
            Watch = analyzed.Count(a => AgeBucket(a.AgeDays) == bucket && _healthScoreService.GetBand(a.HealthScore) == "watch"),
            Critical = analyzed.Count(a => AgeBucket(a.AgeDays) == bucket && _healthScoreService.GetBand(a.HealthScore) == "critical")
        }).ToList();

        return new PriorityMatrixDto { Points = points, ByType = byType, ByAge = byAge };
    }

    public async Task<IList<ContentCandidateDto>> GetAttentionCandidatesAsync(
        AeoContentRefresherSettings settings, int storeId, int languageId)
    {
        var analyzed = await AnalyzeCatalogAsync(settings, storeId, languageId, 500);
        return analyzed
            .Where(a => _healthScoreService.GetBand(a.HealthScore) != "healthy")
            .OrderByDescending(c => c.PriorityScore)
            .ToList();
    }

    public async Task<IList<ContentCandidateDto>> EnrichCandidatesAsync(
        IList<ContentCandidateDto> candidates,
        AeoContentRefresherSettings settings)
    {
        var result = new List<ContentCandidateDto>();
        foreach (var candidate in candidates)
        {
            if (await _snoozeService.IsSnoozedAsync(candidate.ContentType, candidate.EntityId))
                continue;
            if (await _dismissService.IsDismissedAsync(candidate.ContentType, candidate.EntityId))
                continue;

            var provider = _registry.Get(candidate.ContentType);
            var snapshot = await provider.GetSnapshotAsync(candidate);
            var score = _contentScorer.Score(snapshot.Body ?? string.Empty, settings);
            candidate.QualityScore = score.Overall;
            candidate.SeoScore = score.Seo;
            candidate.ReadabilityScore = score.Readability;
            candidate.AeoScore = score.Aeo;

            var flags = await _scanSignalService.EvaluateAsync(candidate, snapshot, settings);
            candidate.FlagChips = flags.ToList();
            candidate.FlagsCount = flags.Count;
            candidate.HealthScore = _healthScoreService.ComputeHealthScore(candidate.QualityScore, flags, candidate.AgeDays);
            candidate.MonthlyVisits = EstimateVisits(candidate);
            candidate.PriorityScore = _healthScoreService.ComputePriorityScore(candidate.HealthScore, candidate.MonthlyVisits, flags);
            candidate.UrlPath = ExtractUrlPath(candidate.AdminEditUrl);
            candidate.NeverReviewed = await _candidateReviewService.IsNeverReviewedAsync(candidate.ContentType, candidate.EntityId);
            candidate.TopInsights = flags.Select(f => f.Text).Take(3).ToList();

            result.Add(candidate);
        }

        return result.OrderByDescending(c => c.PriorityScore).ToList();
    }

    private async Task<IList<ContentCandidateDto>> AnalyzeCatalogAsync(
        AeoContentRefresherSettings settings, int storeId, int languageId, int limit)
    {
        var query = new CandidateQuery
        {
            StoreId = storeId,
            LanguageId = languageId,
            Limit = limit,
            OlderThanDays = 0,
            MaxAgeDays = null
        };

        var raw = await _contentRefresherService.FindRawCandidatesAsync(query, settings);
        return await EnrichCandidatesAsync(raw, settings);
    }

    private static int EstimateVisits(ContentCandidateDto candidate)
    {
        var hash = Math.Abs(candidate.EntityId * 31 + (candidate.ContentType?.GetHashCode() ?? 0));
        return 200 + hash % 4000;
    }

    private static string ExtractUrlPath(string adminEditUrl)
    {
        if (string.IsNullOrWhiteSpace(adminEditUrl))
            return "/";
        try
        {
            var uri = adminEditUrl.Contains("://", StringComparison.Ordinal)
                ? new Uri(adminEditUrl)
                : new Uri("https://local" + (adminEditUrl.StartsWith('/') ? adminEditUrl : "/" + adminEditUrl));
            return uri.AbsolutePath;
        }
        catch
        {
            return adminEditUrl;
        }
    }

    private static string AgeBucket(int ageDays)
    {
        var months = ageDays / 30.4375;
        return months switch
        {
            < 6 => "0-6mo",
            < 12 => "6-12mo",
            < 24 => "1-2yr",
            _ => "2yr+"
        };
    }
}
