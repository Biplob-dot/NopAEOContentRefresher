using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record DashboardStatsModel : BaseNopModel
{
    public int TotalScans { get; set; }
    public int TotalFlagsDetected { get; set; }
    public int TotalAccepted { get; set; }
    public int TotalRejected { get; set; }
    public double AcceptanceRate => TotalScans > 0 ? Math.Round((double)TotalAccepted / TotalScans * 100, 1) : 0;
    public DateTime LastScanDate { get; set; }
    public DateTime LastPublishDate { get; set; }
}

public record CategoryBreakdownModel : BaseNopModel
{
    public List<CategoryStat> Categories { get; set; } = new();
}

public record CategoryStat
{
    public string Category { get; set; }
    public string Label { get; set; }
    public int Count { get; set; }
    public double Percentage => Count > 0 ? Math.Round((double)Count / TotalFlags * 100, 1) : 0;
    public int TotalFlags { get; set; }
}

public record ProviderStatsModel : BaseNopModel
{
    public List<ProviderStat> Providers { get; set; } = new();
}

public record ProviderStat
{
    public string Provider { get; set; }
    public int TotalRuns { get; set; }
    public int TotalFlags { get; set; }
    public int TotalSaves { get; set; }
    public double CostEstimate { get; set; }
    public int ItemsPerRun { get; set; }
    public DateTime LastUsed { get; set; }
}

public record TrendModel : BaseNopModel
{
    public List<TrendPoint> Points { get; set; } = new();
}

public record TrendPoint
{
    public DateTime Date { get; set; }
    public int NewFlags { get; set; }
    public int Accepted { get; set; }
    public int Rejected { get; set; }
    public int Published { get; set; }
}
