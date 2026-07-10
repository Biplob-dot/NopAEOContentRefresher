using Nop.Core;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Plugin.Misc.AeoContentRefresher.Security;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.AeoContentRefresher;

public class AeoContentRefresherPlugin : BasePlugin, IMiscPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly ISettingService _settingService;
    private readonly IScheduleTaskService _scheduleTaskService;
    private readonly IPermissionService _permissionService;
    private readonly IWebHelper _webHelper;

    public AeoContentRefresherPlugin(ILocalizationService localizationService,
        ISettingService settingService,
        IScheduleTaskService scheduleTaskService,
        IPermissionService permissionService,
        IWebHelper webHelper)
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _scheduleTaskService = scheduleTaskService;
        _permissionService = permissionService;
        _webHelper = webHelper;
    }

    public override string GetConfigurationPageUrl() =>
        $"{_webHelper.GetStoreLocation()}Admin/AeoContentRefresher/Configure";

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new AeoContentRefresherSettings
        {
            Provider = "Perplexity",
            Model = "sonar-reasoning-pro",
            DefaultMode = "review",
            OlderThanDays = 365,
            EnabledCategoriesJson = AeoContentRefresherDefaults.DefaultEnabledCategoriesJson
        });

        var task = await _scheduleTaskService.GetTaskByTypeAsync(AeoContentRefresherDefaults.ScheduleTaskType);
        if (task == null)
        {
            await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
            {
                Name = AeoContentRefresherDefaults.ScheduleTaskName,
                Seconds = 86400,
                Type = AeoContentRefresherDefaults.ScheduleTaskType,
                Enabled = false,
                StopOnError = false
            });
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(GetLocaleResources());
        //    await _localizationService.AddOrUpdateLocaleResourceAsync(
        //new Dictionary<string, string>
        //{
        //    ["Plugins.Misc.AeoContentRefresher.Menu"] = "AEO Content Refresher",
        //    ["Plugins.Misc.AeoContentRefresher.Test"] = "Test"
        //});

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetLocaleResources());
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<AeoContentRefresherSettings>();

        var task = await _scheduleTaskService.GetTaskByTypeAsync(AeoContentRefresherDefaults.ScheduleTaskType);
        if (task != null)
            await _scheduleTaskService.DeleteTaskAsync(task);

        foreach (var permission in new[]
        {
            AeoContentRefresherDefaults.Permissions.Manage,
            AeoContentRefresherDefaults.Permissions.Publish,
            AeoContentRefresherDefaults.Permissions.Configure
        })
        {
            var record = (await _permissionService.GetAllPermissionRecordsAsync())
                .FirstOrDefault(p => p.SystemName == permission);
            if (record != null)
                await _permissionService.DeletePermissionRecordAsync(record);
        }

        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.AeoContentRefresher");

        await base.UninstallAsync();
    }

    private static IDictionary<string, string> GetLocaleResources() => new Dictionary<string, string>
    {
        ["Plugins.Misc.AeoContentRefresher.Menu"] = "AEO Content Refresher",
        ["Plugins.Misc.AeoContentRefresher.Dashboard"] = "Dashboard",
        ["Plugins.Misc.AeoContentRefresher.Review"] = "Review queue",
        ["Plugins.Misc.AeoContentRefresher.ReviewQueue.Title"] = "Review queue",
        ["Plugins.Misc.AeoContentRefresher.ReviewQueue.Empty"] = "No runs are awaiting review. Start a refresh from the dashboard.",
        ["Plugins.Misc.AeoContentRefresher.ReviewQueue.OpenStudio"] = "Open studio",
        ["Plugins.Misc.AeoContentRefresher.Log"] = "Audit log",
        ["Plugins.Misc.AeoContentRefresher.Analytics"] = "Analytics",
        ["Plugins.Misc.AeoContentRefresher.Configure"] = "Configuration",
        ["Plugins.Misc.AeoContentRefresher.Scan"] = "Scan",
        ["Plugins.Misc.AeoContentRefresher.Refresh"] = "Refresh",
        ["Plugins.Misc.AeoContentRefresher.Publish"] = "Publish",
        ["Plugins.Misc.AeoContentRefresher.AcceptAll"] = "Accept all",
        ["Plugins.Misc.AeoContentRefresher.RejectAll"] = "Reject all",
        ["Plugins.Misc.AeoContentRefresher.Column.ContentType"] = "Content type",
        ["Plugins.Misc.AeoContentRefresher.Column.Title"] = "Title",
        ["Plugins.Misc.AeoContentRefresher.Column.Status"] = "Status",
        ["Plugins.Misc.AeoContentRefresher.Column.Flags"] = "Flags",
        ["Plugins.Misc.AeoContentRefresher.Column.Created"] = "Created",
        ["Plugins.Misc.AeoContentRefresher.SearchModel.Status"] = "Status",
        ["Plugins.Misc.AeoContentRefresher.SearchModel.ContentType"] = "Content type",
        ["Plugins.Misc.AeoContentRefresher.SearchModel.DateFrom"] = "Date from",
        ["Plugins.Misc.AeoContentRefresher.SearchModel.DateTo"] = "Date to",
        ["Plugins.Misc.AeoContentRefresher.Fields.Provider"] = "LLM provider",
        ["Plugins.Misc.AeoContentRefresher.Fields.Model"] = "LLM model",
        ["Plugins.Misc.AeoContentRefresher.Fields.Model.Hint"] = "Choose a model for the selected provider. Perplexity Sonar models support online reasoning; Groq uses Llama and other open models.",
        ["Plugins.Misc.AeoContentRefresher.Fields.ApiKeyOpenAi"] = "OpenAI API key",
        ["Plugins.Misc.AeoContentRefresher.Fields.ApiKeyAnthropic"] = "Anthropic API key",
        ["Plugins.Misc.AeoContentRefresher.Fields.ApiKeyPerplexity"] = "Perplexity API key",
        ["Plugins.Misc.AeoContentRefresher.Fields.ApiKeyGroq"] = "Groq API key",
        ["Plugins.Misc.AeoContentRefresher.Fields.ApiKey.Required"] = "API key is required for the selected LLM provider.",
        ["Plugins.Misc.AeoContentRefresher.Fields.Provider.Required"] = "LLM provider is required.",
        ["Plugins.Misc.AeoContentRefresher.Fields.Model.Required"] = "LLM model is required.",
        ["Plugins.Misc.AeoContentRefresher.Fields.OlderThanDays"] = "Older than (days)",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultMode"] = "Default mode",
        ["Plugins.Misc.AeoContentRefresher.Fields.UpdateContentDate"] = "Update content date on publish",
        ["Plugins.Misc.AeoContentRefresher.Fields.AddUpdatedNote"] = "Add 'updated' note on publish",
        ["Plugins.Misc.AeoContentRefresher.Fields.ExcludedEntityIds"] = "Excluded entity IDs",
        ["Plugins.Misc.AeoContentRefresher.Fields.ScanAllLanguages"] = "Scan all store languages",
        ["Plugins.Misc.AeoContentRefresher.Fields.EventKeywords"] = "Event keywords",
        ["Plugins.Misc.AeoContentRefresher.Fields.CustomKeywords"] = "Custom keywords",
        ["Plugins.Misc.AeoContentRefresher.Fields.ScheduleContentTypes"] = "Schedule content types",
        ["Plugins.Misc.AeoContentRefresher.Fields.ScheduleMode"] = "Schedule mode",
        ["Plugins.Misc.AeoContentRefresher.Fields.MaxItemsPerRun"] = "Max items per run",
        ["Plugins.Misc.AeoContentRefresher.ScheduledTask"] = "Scheduled task",
        ["Plugins.Misc.AeoContentRefresher.ExportCsv"] = "Export CSV",
        ["Plugins.Misc.AeoContentRefresher.Mode.Review"] = "Review",
        ["Plugins.Misc.AeoContentRefresher.Mode.Auto"] = "Auto",
        ["Plugins.Misc.AeoContentRefresher.AlreadyInProgress"] = "This content item is already being refreshed.",
        ["Plugins.Misc.AeoContentRefresher.BudgetExceeded"] = "Daily LLM budget cap reached. Increase the cap in Configuration or try again tomorrow.",
        ["Security.Permission.Misc.AeoContentRefresher.Manage"] = "AEO Content Refresher — Manage",
        ["Security.Permission.Misc.AeoContentRefresher.Publish"] = "AEO Content Refresher — Publish",
        ["Security.Permission.Misc.AeoContentRefresher.Configure"] = "AEO Content Refresher — Configure",

        // Brand Voice tab
        ["Plugins.Misc.AeoContentRefresher.Fields.BrandVoicePersona"] = "Brand voice persona",
        ["Plugins.Misc.AeoContentRefresher.Fields.BrandVoicePersona.Hint"] = "Describe your brand's voice and personality. The AI will use this as context when rewriting content.",
        ["Plugins.Misc.AeoContentRefresher.Fields.AlwaysSayPhrases"] = "Always-say phrases",
        ["Plugins.Misc.AeoContentRefresher.Fields.AlwaysSayPhrases.Hint"] = "Comma-separated phrases the AI must include in every refresh (e.g. 'shop now', 'free shipping').",
        ["Plugins.Misc.AeoContentRefresher.Fields.NeverSayPhrases"] = "Never-say phrases",
        ["Plugins.Misc.AeoContentRefresher.Fields.NeverSayPhrases.Hint"] = "Comma-separated phrases the AI must never use (e.g. competitor names, deprecated products).",
        ["Plugins.Misc.AeoContentRefresher.Fields.ForbiddenWords"] = "Forbidden words",
        ["Plugins.Misc.AeoContentRefresher.Fields.ForbiddenWords.Hint"] = "Comma-separated individual words the AI must not produce.",
        ["Plugins.Misc.AeoContentRefresher.Fields.BrandKeywords"] = "Brand keywords",
        ["Plugins.Misc.AeoContentRefresher.Fields.BrandKeywords.Hint"] = "Comma-separated keywords the AI should weave into refreshed content for SEO.",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultTone"] = "Default tone",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultTone.Hint"] = "The default tone applied to all AI rewrites unless overridden per content type.",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultStyle"] = "Default writing style",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultStyle.Hint"] = "The default prose style (e.g. Conversational, Formal, Technical) applied to all AI rewrites.",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultReadingLevel"] = "Default reading level",
        ["Plugins.Misc.AeoContentRefresher.Fields.DefaultReadingLevel.Hint"] = "Target reading level for all AI-generated content (e.g. General, Expert, Simple).",

        // Prompts tab
        ["Plugins.Misc.AeoContentRefresher.Fields.BlogPromptTemplate"] = "Blog post prompt template",
        ["Plugins.Misc.AeoContentRefresher.Fields.BlogPromptTemplate.Hint"] = "Custom system-prompt template for blog posts. Leave blank to use the built-in default.",
        ["Plugins.Misc.AeoContentRefresher.Fields.NewsPromptTemplate"] = "News item prompt template",
        ["Plugins.Misc.AeoContentRefresher.Fields.NewsPromptTemplate.Hint"] = "Custom system-prompt template for news items. Leave blank to use the built-in default.",
        ["Plugins.Misc.AeoContentRefresher.Fields.TopicPromptTemplate"] = "Topic page prompt template",
        ["Plugins.Misc.AeoContentRefresher.Fields.TopicPromptTemplate.Hint"] = "Custom system-prompt template for topic pages. Leave blank to use the built-in default.",
        ["Plugins.Misc.AeoContentRefresher.Fields.ProductPromptTemplate"] = "Product prompt template",
        ["Plugins.Misc.AeoContentRefresher.Fields.ProductPromptTemplate.Hint"] = "Custom system-prompt template for product descriptions. Leave blank to use the built-in default.",

        // Limits & Safety tab
        ["Plugins.Misc.AeoContentRefresher.Fields.WordCountDeltaCapPct"] = "Max word-count change (%)",
        ["Plugins.Misc.AeoContentRefresher.Fields.WordCountDeltaCapPct.Hint"] = "The AI's output will be rejected if it differs from the original word count by more than this percentage (0 = no cap).",
        ["Plugins.Misc.AeoContentRefresher.Fields.DailyCostCapUsd"] = "Daily cost cap (USD)",
        ["Plugins.Misc.AeoContentRefresher.Fields.DailyCostCapUsd.Hint"] = "Maximum LLM spend per day in USD. Runs are blocked once this limit is reached (0 = no cap).",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostCapConfirmThresholdUsd"] = "Confirm-before-run threshold (USD)",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostCapConfirmThresholdUsd.Hint"] = "If an estimated run cost exceeds this amount, the user is prompted to confirm before proceeding.",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostPer1kInputTokens"] = "Cost per 1 k input tokens (USD)",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostPer1kInputTokens.Hint"] = "Your provider's price per 1,000 input tokens, used for cost estimation.",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostPer1kOutputTokens"] = "Cost per 1 k output tokens (USD)",
        ["Plugins.Misc.AeoContentRefresher.Fields.CostPer1kOutputTokens.Hint"] = "Your provider's price per 1,000 output tokens, used for cost estimation.",
        ["Plugins.Misc.AeoContentRefresher.Fields.AuditRetentionDays"] = "Audit log retention (days)",
        ["Plugins.Misc.AeoContentRefresher.Fields.AuditRetentionDays.Hint"] = "Refresh run records older than this many days are automatically purged (0 = keep forever).",
        ["Plugins.Misc.AeoContentRefresher.Fields.SkipIfBudgetInsufficient"] = "Skip if budget insufficient",
        ["Plugins.Misc.AeoContentRefresher.Fields.SkipIfBudgetInsufficient.Hint"] = "When enabled, the scheduled task will skip processing if the daily cost cap has already been reached.",

        // ▲ v4 — Dashboard
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Title"] = "Content Freshness Console",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.MonitoredCount"] = "{0} items monitored",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Kpi.CatalogHealth"] = "Catalog Health",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Kpi.NeedsAttention"] = "Needs Attention",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Kpi.Refreshed30d"] = "Refreshed · 30d",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Kpi.EstSpend30d"] = "Est. Spend · 30d",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.ReconcileBanner"] = "Numbers reconcile: {0} monitored → {1} need attention ({2} critical + {3} watch) → after filters, {4} shown below.",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.PriorityMatrix"] = "Priority Matrix",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.PriorityMatrix.Hint"] = "impact × staleness — fix the top-right first",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.StaleCandidates"] = "Stale Candidates",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.ScanSignals"] = "Scan Signals",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.MarkReviewed"] = "Mark reviewed",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.Dismiss"] = "Dismiss",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.CriticalOnly"] = "Critical only",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.HighTraffic"] = "High traffic",
        ["Plugins.Misc.AeoContentRefresher.Dashboard.SavedViews"] = "Saved views"
    };
}
