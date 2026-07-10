using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.Provider")]
    public string? Provider { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.Model")]
    public string? LlmModel { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ApiKeyOpenAi")]
    [DataType(DataType.Password)]
    public string? ApiKeyOpenAi { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ApiKeyAnthropic")]
    [DataType(DataType.Password)]
    public string? ApiKeyAnthropic { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ApiKeyPerplexity")]
    [DataType(DataType.Password)]
    public string? ApiKeyPerplexity { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ApiKeyGroq")]
    [DataType(DataType.Password)]
    public string? ApiKeyGroq { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.DefaultMode")]
    public string? DefaultMode { get; set; }

    public int OlderThanDays { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.UpdateContentDate")]
    public bool UpdateContentDate { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.AddUpdatedNote")]
    public bool AddUpdatedNote { get; set; }

    public int MaxItemsPerRun { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ExcludedEntityIds")]
    public string? ExcludedEntityIds { get; set; }

    public bool EnableBlogPosts { get; set; }
    public bool EnableNewsItems { get; set; }
    public bool EnableTopics { get; set; }
    public bool EnableProducts { get; set; }
    public bool EnablePastYear { get; set; }
    public bool EnableExplicitDate { get; set; }
    public bool EnableRelativeTime { get; set; }
    public bool EnableFuture { get; set; }
    public bool EnableNovelty { get; set; }
    public bool EnableQuarterSeason { get; set; }
    public bool EnableEvents { get; set; }
    public bool EnableStatPhrases { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.EventKeywords")]
    public string? EventKeywords { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.CustomKeywords")]
    public string? CustomKeywords { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ScanAllLanguages")]
    public bool ScanAllLanguages { get; set; }

    public bool ScheduleTaskEnabled { get; set; }
    public int ScheduleIntervalSeconds { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ScheduleContentTypes")]
    public string? ScheduleContentTypes { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ScheduleMode")]
    public string? ScheduleMode { get; set; }

    // ▲ v3 — Brand Voice tab
    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.BrandVoicePersona")]
    public string? BrandVoicePersona { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.AlwaysSayPhrases")]
    public string? AlwaysSayPhrases { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.NeverSayPhrases")]
    public string? NeverSayPhrases { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ForbiddenWords")]
    public string? ForbiddenWords { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.BrandKeywords")]
    public string? BrandKeywords { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.DefaultTone")]
    public string? DefaultTone { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.DefaultStyle")]
    public string? DefaultStyle { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.DefaultReadingLevel")]
    public string? DefaultReadingLevel { get; set; }

    // ▲ v3 — Prompts tab
    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.BlogPromptTemplate")]
    public string? BlogPromptTemplate { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.NewsPromptTemplate")]
    public string? NewsPromptTemplate { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.TopicPromptTemplate")]
    public string? TopicPromptTemplate { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.ProductPromptTemplate")]
    public string? ProductPromptTemplate { get; set; }

    // ▲ v3 — Limits & Safety tab
    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.WordCountDeltaCapPct")]
    public int WordCountDeltaCapPct { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.DailyCostCapUsd")]
    public decimal DailyCostCapUsd { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.CostCapConfirmThresholdUsd")]
    public decimal CostCapConfirmThresholdUsd { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.CostPer1kInputTokens")]
    public decimal CostPer1kInputTokens { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.CostPer1kOutputTokens")]
    public decimal CostPer1kOutputTokens { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.AuditRetentionDays")]
    public int AuditRetentionDays { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.Fields.SkipIfBudgetInsufficient")]
    public bool SkipIfBudgetInsufficient { get; set; }

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableProviders { get; set; } = new List<SelectListItem>();

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableModels { get; set; } = new List<SelectListItem>();

    [BindNever]
    [ValidateNever]
    public string? LlmModelCatalogJson { get; set; }

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableModes { get; set; } = new List<SelectListItem>();

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableTones { get; set; } = new List<SelectListItem>();

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableStyles { get; set; } = new List<SelectListItem>();

    [BindNever]
    [ValidateNever]
    public IList<SelectListItem> AvailableReadingLevels { get; set; } = new List<SelectListItem>();
}
