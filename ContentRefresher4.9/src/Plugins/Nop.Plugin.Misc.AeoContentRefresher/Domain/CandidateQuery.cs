namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class CandidateQuery
{
    public int StoreId { get; set; }
    public int LanguageId { get; set; }
    public IList<string> ContentTypes { get; set; } = new List<string>();
    public string BlogTag { get; set; }
    public int CategoryId { get; set; }
    public int Limit { get; set; } = 50;
    // When set, overrides AeoContentRefresherSettings.OlderThanDays for this scan
    public int? OlderThanDays { get; set; }
    // When set, excludes content older than this many days
    public int? MaxAgeDays { get; set; }

    // ▲ Smart Review — scan mode controls detection method
    public string ScanMode { get; set; } = "age+quality"; // "age" | "quality" | "age+quality"
    public int? MinQualityScore { get; set; }              // Only flag content below this score (0-100)
}
