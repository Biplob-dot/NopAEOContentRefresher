using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.AeoContentRefresher;

public class AeoContentRefresherSettings : ISettings
{
    // --- LLM ---
    public string Provider { get; set; } = "Perplexity";
    public string Model { get; set; } = "sonar-reasoning-pro";
    public string ApiKeyOpenAi { get; set; } = string.Empty;
    public string ApiKeyAnthropic { get; set; } = string.Empty;
    public string ApiKeyPerplexity { get; set; } = string.Empty;
    public string ApiKeyGroq { get; set; } = string.Empty;

    // --- Scanner ---
    public string DefaultMode { get; set; } = "review";
    public int OlderThanDays { get; set; } = 365;
    public bool EnableBlogPosts { get; set; } = true;
    public bool EnableNewsItems { get; set; } = true;
    public bool EnableTopics { get; set; } = true;
    public bool EnableProducts { get; set; } = true;
    public string EnabledCategoriesJson { get; set; } = AeoContentRefresherDefaults.DefaultEnabledCategoriesJson;
    public string CustomKeywords { get; set; } = string.Empty;
    public string EventKeywords { get; set; } = string.Empty;
    public bool ScanAllLanguages { get; set; }

    // --- Publishing ---
    public bool UpdateContentDate { get; set; } = true;
    public bool AddUpdatedNote { get; set; } = true;
    public int AuditRetentionDays { get; set; } = 90;

    // --- Schedule ---
    public bool ScheduleTaskEnabled { get; set; }
    public int ScheduleIntervalSeconds { get; set; } = 86400;
    public string ScheduleContentTypes { get; set; } = "BlogPost";
    public string ScheduleMode { get; set; } = "auto";
    public bool SkipIfBudgetInsufficient { get; set; }

    // --- Limits & Safety ---
    public int MaxItemsPerRun { get; set; } = 25;
    public string ExcludedEntityIds { get; set; } = string.Empty;
    public int WordCountDeltaCapPct { get; set; } = 15;
    public decimal DailyCostCapUsd { get; set; } = 10m;
    public decimal CostCapConfirmThresholdUsd { get; set; } = 5m;

    // --- Cost estimator ---
    public decimal CostPer1kInputTokens { get; set; } = 0.001m;
    public decimal CostPer1kOutputTokens { get; set; } = 0.002m;

    // ▲ v3 ADDITION — Brand Voice
    public string BrandVoicePersona { get; set; } = string.Empty;
    public string AlwaysSayPhrases { get; set; } = string.Empty;
    public string NeverSayPhrases { get; set; } = string.Empty;
    public string ForbiddenWords { get; set; } = string.Empty;
    public string BrandKeywords { get; set; } = string.Empty;

    // ▲ v3 ADDITION — Tone / Style / Reading Level defaults
    public string DefaultTone { get; set; } = "Professional";
    public string DefaultStyle { get; set; } = "Concise";
    public string DefaultReadingLevel { get; set; } = "HighSchool";

    // ▲ v3 ADDITION — per-content-type prompt templates (null = use built-in default)
    public string BlogPromptTemplate { get; set; }
    public string NewsPromptTemplate { get; set; }
    public string TopicPromptTemplate { get; set; }
    public string ProductPromptTemplate { get; set; }

    // ▲ v3 ADDITION — snooze data (serialised JSON: "Type|Id": "ISO-date-string")
    public string SnoozedEntitiesJson { get; set; } = "{}";

    // ▲ v4 ADDITION
    public DateTime? LastScanCompletedOnUtc { get; set; }
    public string DismissedEntitiesJson { get; set; } = "{}";
    public string AnalyticsProvider { get; set; }
    public string ScanSignalsJson { get; set; } = "{}";
    public string ReviewedEntitiesJson { get; set; } = "{}";
}
