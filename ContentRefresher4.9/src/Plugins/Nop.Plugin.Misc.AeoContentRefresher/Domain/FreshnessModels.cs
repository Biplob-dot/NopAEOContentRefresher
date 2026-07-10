namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class FlagChipDto
{
    public string Text { get; set; }
    public string Severity { get; set; } = "amber";
    public int Weight { get; set; } = 4;
}

public class FreshnessStatsDto
{
    public int MonitoredCount { get; set; }
    public int HealthScore { get; set; }
    public HealthBandsDto HealthBands { get; set; } = new();
    public int HealthTrendPoints { get; set; }
    public int NeedsAttentionCount { get; set; }
    public int CriticalCount { get; set; }
    public int WatchCount { get; set; }
    public int RefreshedLast30d { get; set; }
    public int RefreshedTrendDelta { get; set; }
    public int InReviewCount { get; set; }
    public decimal EstimatedSpendUsd { get; set; }
    public decimal AvgCostPerRefreshUsd { get; set; }
    public bool WithinBudget { get; set; }
    public DateTime? LastScanCompletedOnUtc { get; set; }
    public int? NextScanSeconds { get; set; }
    public string ScanStatus { get; set; } = "green";
}

public class HealthBandsDto
{
    public int Healthy { get; set; }
    public int Watch { get; set; }
    public int Critical { get; set; }
}

public class PriorityMatrixPointDto
{
    public string EntityType { get; set; }
    public int EntityId { get; set; }
    public string Title { get; set; }
    public string Url { get; set; }
    public int HealthScore { get; set; }
    public int MonthlyVisits { get; set; }
    public double RevenueImpact { get; set; }
    public double Staleness { get; set; }
    public string FlagsSummary { get; set; }
}

public class PriorityMatrixDto
{
    public IList<PriorityMatrixPointDto> Points { get; set; } = new List<PriorityMatrixPointDto>();
    public IList<MatrixTypeBandDto> ByType { get; set; } = new List<MatrixTypeBandDto>();
    public IList<MatrixAgeBandDto> ByAge { get; set; } = new List<MatrixAgeBandDto>();
}

public class MatrixTypeBandDto
{
    public string ContentType { get; set; }
    public int Healthy { get; set; }
    public int Watch { get; set; }
    public int Critical { get; set; }
}

public class MatrixAgeBandDto
{
    public string Bucket { get; set; }
    public int Healthy { get; set; }
    public int Watch { get; set; }
    public int Critical { get; set; }
}

public class ScanSignalDefinition
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public int DefaultWeight { get; set; } = 5;
    public string ThresholdKind { get; set; } = "none";
    public int? DefaultThreshold { get; set; }
    public string ScannerCategoryKey { get; set; }
}

public class ScanSignalStateDto
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public bool Enabled { get; set; }
    public int Weight { get; set; }
    public string ThresholdKind { get; set; }
    public int? Threshold { get; set; }
}

public class SaveScanSignalsRequest
{
    public IList<ScanSignalStateDto> Signals { get; set; } = new List<ScanSignalStateDto>();
}

public class EntityActionRequest
{
    public string ContentType { get; set; }
    public int EntityId { get; set; }
    public string Reason { get; set; }
}
