using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record DashboardModel : BaseNopModel
{
    public IList<string> SelectedContentTypes { get; set; } = new List<string>();
    public int OlderThanDays { get; set; }
    public string BlogTag { get; set; }
    public int CategoryId { get; set; }
    public string Mode { get; set; } = "review";
    public IList<SelectListItem> AvailableContentTypes { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableModes { get; set; } = new List<SelectListItem>();

    // v4 server-rendered KPI hints (full data loaded via GetFreshnessStats)
    public int MonitoredCount { get; set; }
    public int HealthScore { get; set; }
    public int CriticalCount { get; set; }
    public int WatchCount { get; set; }
    public int NeedsAttentionCount { get; set; }
    public int RefreshedLast30d { get; set; }
    public int RefreshedTrendDelta { get; set; }
    public int InReviewCount { get; set; }
    public decimal EstimatedSpendUsd { get; set; }
    public decimal AvgCostPerRefreshUsd { get; set; }
    public bool WithinBudget { get; set; }
    public int HealthBandHealthy { get; set; }
    public int HealthBandWatch { get; set; }
    public int HealthBandCritical { get; set; }
    public int HealthTrendPoints { get; set; }
    public string ScanStatus { get; set; } = "green";
    public DateTime? LastScanCompletedOnUtc { get; set; }
    public int? NextScanSeconds { get; set; }
    public bool CanConfigure { get; set; }
}
