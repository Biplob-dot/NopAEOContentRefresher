namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class ContentCandidateDto
{
    public int EntityId { get; set; }
    public string ContentType { get; set; }
    public string Title { get; set; }
    public int LanguageId { get; set; }
    public string ContentField { get; set; }
    public DateTime LastDate { get; set; }
    public string AdminEditUrl { get; set; }

    // Computed — populated by content providers for dashboard display
    public int AgeDays => LastDate == default ? 0 : (int)(DateTime.UtcNow - LastDate).TotalDays;
    public int FlagsCount { get; set; }
    public int EstimatedTokens { get; set; }

    // ▲ Smart Review — content quality scores (0-100, populated by ContentScorerService)
    public int QualityScore { get; set; }         // Overall score 0-100
    public int SeoScore { get; set; }
    public int ReadabilityScore { get; set; }
    public int AeoScore { get; set; }             // AI Engine Optimization
    public int ConversionScore { get; set; }
    public int BrandScore { get; set; }
    public IList<string> TopInsights { get; set; } = new List<string>(); // Top 3 improvement suggestions

    // ▲ Smart Review — AI-powered staleness detection beyond dates
    public bool NeedsPolish { get; set; }          // Content is thin, poorly written, or lacks structure
    public bool HasBetterVersionAvailable { get; set; } // Better/updated version likely exists
    public bool IsOutdatedContent { get; set; }     // Content is substantively outdated (beyond just dates)
    public string SmartFlagReason { get; set; }     // AI-generated reason for smart flag

    // ▲ Scan mode — how this candidate was detected
    public string DetectionMethod { get; set; }     // "age" | "quality" | "both"

    // ▲ v4 — Freshness Console
    public int HealthScore { get; set; }
    public decimal PriorityScore { get; set; }
    public string UrlPath { get; set; }
    public int MonthlyVisits { get; set; }
    public IList<FlagChipDto> FlagChips { get; set; } = new List<FlagChipDto>();
    public bool NeverReviewed { get; set; }
}
