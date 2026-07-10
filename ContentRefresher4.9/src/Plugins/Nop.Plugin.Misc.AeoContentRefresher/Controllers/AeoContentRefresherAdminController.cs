using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Plugin.Misc.AeoContentRefresher.Models;
using Nop.Plugin.Misc.AeoContentRefresher.Models.Factories;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Content;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;
using Nop.Services.Blogs;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.AeoContentRefresher.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
[Route("Admin/AeoContentRefresher/[action]")]
public class AeoContentRefresherAdminController : BasePluginController
{
    private readonly IContentRefresherService _contentRefresherService;
    private readonly IRefreshRunService _refreshRunService;
    private readonly IRefreshRunModelFactory _modelFactory;
    private readonly IAnalyticsService _analyticsService;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly IPermissionService _permissionService;
    private readonly IEncryptionService _encryptionService;
    private readonly IScheduleTaskService _scheduleTaskService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IInlineDiffService _inlineDiffService;
    private readonly ContentProviderRegistry _registry;
    private readonly IVariantService _variantService;
    private readonly ISnoozeService _snoozeService;
    private readonly IUsageEventService _usageEventService;
    private readonly ILlmBudgetService _budgetService;
    private readonly ILlmSuggesterService _llmSuggesterService;
    private readonly IPromptComposerService _promptComposer;
    private readonly IContentScorerService _contentScorer;
    private readonly IContentStudioService _contentStudio;
    private readonly IFreshnessDashboardService _freshnessDashboardService;
    private readonly ICandidateReviewService _candidateReviewService;
    private readonly IDismissService _dismissService;
    private readonly IScanSignalService _scanSignalService;

    public AeoContentRefresherAdminController(
        IContentRefresherService contentRefresherService,
        IRefreshRunService refreshRunService,
        IRefreshRunModelFactory modelFactory,
        IAnalyticsService analyticsService,
        ISettingService settingService,
        IStoreContext storeContext,
        IWorkContext workContext,
        IPermissionService permissionService,
        IEncryptionService encryptionService,
        IScheduleTaskService scheduleTaskService,
        INotificationService notificationService,
        ILocalizationService localizationService,
        IGenericAttributeService genericAttributeService,
        IInlineDiffService inlineDiffService,
        ContentProviderRegistry registry,
        IVariantService variantService,
        ISnoozeService snoozeService,
        IUsageEventService usageEventService,
        ILlmBudgetService budgetService,
        ILlmSuggesterService llmSuggesterService,
        IPromptComposerService promptComposer,
        IContentScorerService contentScorer,
        IContentStudioService contentStudio,
        IFreshnessDashboardService freshnessDashboardService,
        ICandidateReviewService candidateReviewService,
        IDismissService dismissService,
        IScanSignalService scanSignalService)
    {
        _contentRefresherService = contentRefresherService;
        _refreshRunService       = refreshRunService;
        _modelFactory            = modelFactory;
        _analyticsService        = analyticsService;
        _settingService          = settingService;
        _storeContext            = storeContext;
        _workContext             = workContext;
        _permissionService       = permissionService;
        _encryptionService       = encryptionService;
        _scheduleTaskService     = scheduleTaskService;
        _notificationService     = notificationService;
        _localizationService     = localizationService;
        _genericAttributeService = genericAttributeService;
        _inlineDiffService       = inlineDiffService;
        _registry                = registry;
        _variantService          = variantService;
        _snoozeService           = snoozeService;
        _usageEventService       = usageEventService;
        _budgetService           = budgetService;
        _llmSuggesterService     = llmSuggesterService;
        _promptComposer          = promptComposer;
        _contentScorer           = contentScorer;
        _contentStudio           = contentStudio;
        _freshnessDashboardService = freshnessDashboardService;
        _candidateReviewService  = candidateReviewService;
        _dismissService          = dismissService;
        _scanSignalService       = scanSignalService;
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Configure)]
    public async Task<IActionResult> Configure()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);

        var model = MapSettingsToModel(settings);
        model.ApiKeyOpenAi = MaskKey(settings.ApiKeyOpenAi);
        model.ApiKeyAnthropic = MaskKey(settings.ApiKeyAnthropic);
        model.ApiKeyPerplexity = MaskKey(settings.ApiKeyPerplexity);
        model.ApiKeyGroq = MaskKey(settings.ApiKeyGroq);
        PrepareConfigureLists(model);

        return View("~/Plugins/Misc.AeoContentRefresher/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Configure)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);

        ClearInactiveApiKeyModelState(model);
        await ValidateSelectedProviderApiKeyAsync(model, settings);

        if (!ModelState.IsValid)
        {
            PrepareConfigureLists(model);
            model.ApiKeyOpenAi = MaskKey(settings.ApiKeyOpenAi);
            model.ApiKeyAnthropic = MaskKey(settings.ApiKeyAnthropic);
            model.ApiKeyPerplexity = MaskKey(settings.ApiKeyPerplexity);
            model.ApiKeyGroq = MaskKey(settings.ApiKeyGroq);

            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                if (!string.IsNullOrWhiteSpace(error.ErrorMessage))
                    _notificationService.ErrorNotification(error.ErrorMessage);
            }

            return View("~/Plugins/Misc.AeoContentRefresher/Views/Configure.cshtml", model);
        }

        settings.Provider = model.Provider;
        settings.Model = model.LlmModel;
        settings.DefaultMode = model.DefaultMode;
        settings.OlderThanDays = model.OlderThanDays;
        settings.UpdateContentDate = model.UpdateContentDate;
        settings.AddUpdatedNote = model.AddUpdatedNote;
        settings.AuditRetentionDays = model.AuditRetentionDays;
        settings.MaxItemsPerRun = model.MaxItemsPerRun;
        settings.ExcludedEntityIds = model.ExcludedEntityIds;
        settings.EnableBlogPosts = model.EnableBlogPosts;
        settings.EnableNewsItems = model.EnableNewsItems;
        settings.EnableTopics = model.EnableTopics;
        settings.EnableProducts = model.EnableProducts;
        settings.CustomKeywords = model.CustomKeywords;
        settings.EventKeywords = model.EventKeywords;
        settings.ScanAllLanguages = model.ScanAllLanguages;
        settings.ScheduleTaskEnabled = model.ScheduleTaskEnabled;
        settings.ScheduleIntervalSeconds = Math.Clamp(model.ScheduleIntervalSeconds, 3600, 2592000);
        settings.ScheduleContentTypes = model.ScheduleContentTypes;
        settings.ScheduleMode = model.ScheduleMode;
        settings.SkipIfBudgetInsufficient = model.SkipIfBudgetInsufficient;
        // Limits & Safety
        settings.WordCountDeltaCapPct = model.WordCountDeltaCapPct;
        settings.DailyCostCapUsd = model.DailyCostCapUsd;
        settings.CostCapConfirmThresholdUsd = model.CostCapConfirmThresholdUsd;
        settings.CostPer1kInputTokens = model.CostPer1kInputTokens;
        settings.CostPer1kOutputTokens = model.CostPer1kOutputTokens;
        // Brand Voice
        settings.BrandVoicePersona = model.BrandVoicePersona;
        settings.AlwaysSayPhrases = model.AlwaysSayPhrases;
        settings.NeverSayPhrases = model.NeverSayPhrases;
        settings.ForbiddenWords = model.ForbiddenWords;
        settings.BrandKeywords = model.BrandKeywords;
        settings.DefaultTone = model.DefaultTone;
        settings.DefaultStyle = model.DefaultStyle;
        settings.DefaultReadingLevel = model.DefaultReadingLevel;
        // Prompt templates
        settings.BlogPromptTemplate = model.BlogPromptTemplate;
        settings.NewsPromptTemplate = model.NewsPromptTemplate;
        settings.TopicPromptTemplate = model.TopicPromptTemplate;
        settings.ProductPromptTemplate = model.ProductPromptTemplate;

        settings.EnabledCategoriesJson = JsonSerializer.Serialize(new Dictionary<string, bool>
        {
            ["PastYear"] = model.EnablePastYear,
            ["ExplicitDate"] = model.EnableExplicitDate,
            ["RelativeTime"] = model.EnableRelativeTime,
            ["Future"] = model.EnableFuture,
            ["Novelty"] = model.EnableNovelty,
            ["QuarterSeason"] = model.EnableQuarterSeason,
            ["Events"] = model.EnableEvents,
            ["StatPhrases"] = model.EnableStatPhrases
        });

        if (!IsMaskedKey(model.ApiKeyOpenAi))
            settings.ApiKeyOpenAi = string.IsNullOrWhiteSpace(model.ApiKeyOpenAi)
                ? string.Empty
                : _encryptionService.EncryptText(model.ApiKeyOpenAi);
        if (!IsMaskedKey(model.ApiKeyAnthropic))
            settings.ApiKeyAnthropic = string.IsNullOrWhiteSpace(model.ApiKeyAnthropic)
                ? string.Empty
                : _encryptionService.EncryptText(model.ApiKeyAnthropic);
        if (!IsMaskedKey(model.ApiKeyPerplexity))
            settings.ApiKeyPerplexity = string.IsNullOrWhiteSpace(model.ApiKeyPerplexity)
                ? string.Empty
                : _encryptionService.EncryptText(model.ApiKeyPerplexity);
        if (!IsMaskedKey(model.ApiKeyGroq))
            settings.ApiKeyGroq = string.IsNullOrWhiteSpace(model.ApiKeyGroq)
                ? string.Empty
                : _encryptionService.EncryptText(model.ApiKeyGroq);

        await _settingService.SaveSettingAsync(settings, storeScope);

        var task = await _scheduleTaskService.GetTaskByTypeAsync(AeoContentRefresherDefaults.ScheduleTaskType);
        if (task != null)
        {
            task.Enabled = settings.ScheduleTaskEnabled;
            task.Seconds = settings.ScheduleIntervalSeconds;
            await _scheduleTaskService.UpdateTaskAsync(task);
        }

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Dashboard()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
        var store = await _storeContext.GetCurrentStoreAsync();
        var lang = await _workContext.GetWorkingLanguageAsync();
        var stats = await _freshnessDashboardService.GetStatsAsync(settings, storeScope, store.Id, lang.Id);
        var canConfigure = await _permissionService.AuthorizeAsync(AeoContentRefresherDefaults.Permissions.Configure);

        var model = new DashboardModel
        {
            OlderThanDays = settings.OlderThanDays,
            Mode = settings.DefaultMode,
            AvailableContentTypes = GetContentTypeList(),
            AvailableModes = new List<SelectListItem>
            {
                new(await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Mode.Review"), "review"),
                new(await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Mode.Auto"), "auto")
            },
            MonitoredCount = stats.MonitoredCount,
            HealthScore = stats.HealthScore,
            CriticalCount = stats.CriticalCount,
            WatchCount = stats.WatchCount,
            NeedsAttentionCount = stats.NeedsAttentionCount,
            RefreshedLast30d = stats.RefreshedLast30d,
            RefreshedTrendDelta = stats.RefreshedTrendDelta,
            InReviewCount = stats.InReviewCount,
            EstimatedSpendUsd = stats.EstimatedSpendUsd,
            AvgCostPerRefreshUsd = stats.AvgCostPerRefreshUsd,
            WithinBudget = stats.WithinBudget,
            HealthBandHealthy = stats.HealthBands.Healthy,
            HealthBandWatch = stats.HealthBands.Watch,
            HealthBandCritical = stats.HealthBands.Critical,
            HealthTrendPoints = stats.HealthTrendPoints,
            ScanStatus = stats.ScanStatus,
            LastScanCompletedOnUtc = stats.LastScanCompletedOnUtc,
            NextScanSeconds = stats.NextScanSeconds,
            CanConfigure = canConfigure
        };

        return View("~/Plugins/Misc.AeoContentRefresher/Views/Dashboard.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Scan([FromBody] ScanRequest request)
    {
        var settings = await LoadSettingsAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var workingLanguage = await _workContext.GetWorkingLanguageAsync();
        var scanMode = request?.ScanMode ?? "age+quality";

        var query = new CandidateQuery
        {
            StoreId       = store.Id,
            LanguageId    = workingLanguage.Id,
            ContentTypes  = request?.SelectedContentTypes ?? new List<string>(),
            BlogTag       = request?.BlogTag,
            OlderThanDays = request?.OlderThanDays,
            MaxAgeDays    = request?.MaxAgeDays,
            Limit         = Math.Min(settings.MaxItemsPerRun, 200),
            ScanMode      = scanMode,
            MinQualityScore = request?.MinQualityScore
        };

        var results = await _contentRefresherService.FindCandidatesAsync(query, settings);
        var enriched = (await _freshnessDashboardService.EnrichCandidatesAsync(results.ToList(), settings))
            .Where(c => c.HealthScore < 70 || c.FlagsCount > 0)
            .ToList();

        settings.LastScanCompletedOnUtc = DateTime.UtcNow;
        await _settingService.SaveSettingAsync(settings);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var entry = new ScanCacheEntry { ScannedAtUtc = DateTime.UtcNow, Results = enriched };

        await _genericAttributeService.SaveAttributeAsync(customer, AeoContentRefresherDefaults.CacheKeys.ScanResult,
            JsonSerializer.Serialize(entry), store.Id);

        return Json(new { success = true, results = enriched });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ScanLast()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var json = await _genericAttributeService.GetAttributeAsync<string>(customer,
            AeoContentRefresherDefaults.CacheKeys.ScanResult, store.Id);

        if (string.IsNullOrEmpty(json))
            return Json(new { success = true, results = Array.Empty<ContentCandidateDto>() });

        var entry = JsonSerializer.Deserialize<ScanCacheEntry>(json);
        if (entry == null || entry.ScannedAtUtc < DateTime.UtcNow.AddHours(-2))
            return Json(new { success = true, results = Array.Empty<ContentCandidateDto>(), stale = true });

        return Json(new { success = true, results = entry.Results, scannedAtUtc = entry.ScannedAtUtc });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ScanClear()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        await _genericAttributeService.SaveAttributeAsync<string>(customer,
            AeoContentRefresherDefaults.CacheKeys.ScanResult, null, store.Id);
        return Json(new { success = true });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetPendingRuns()
    {
        var pending = await _refreshRunService.ListRunsAsync("AwaitingReview", null, null, null, 0, 200);
        return Json(pending.Select(r => new { entityId = r.EntityId, contentType = r.ContentType, runId = r.Id, flagsCount = r.FlagsCount }));
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Refresh([FromBody] ContentCandidateDto candidate, [FromQuery] string mode)
    {
        var settings = await LoadSettingsAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var refreshMode = mode?.Equals("auto", StringComparison.OrdinalIgnoreCase) == true
            ? RefreshMode.Auto
            : RefreshMode.Review;

        var result = await _contentRefresherService.RefreshContentAsync(candidate, settings, customer.Id, refreshMode);
        if (result.AlreadyInProgress)
            return Conflict(new { message = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.AlreadyInProgress") });

        if (result.BudgetExceeded)
        {
            var budgetMessage = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.BudgetExceeded");
            return StatusCode(402, new
            {
                success = false,
                budgetExceeded = true,
                message = string.IsNullOrWhiteSpace(budgetMessage) ? result.Message : budgetMessage
            });
        }

        // Return runId even if 0 (for no flags case)
        return Json(new { success = true, runId = result.RunId, flagsCount = result.FlagsCount, mode = mode });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Review(int? runId = null)
    {
        if (!runId.HasValue || runId.Value <= 0)
        {
            var searchModel = new RefreshRunSearchModel
            {
                StatusFilter = nameof(RunStatus.AwaitingReview),
                Start = 0,
                Length = 200
            };
            await _modelFactory.PrepareRefreshRunSearchModelAsync(searchModel);
            var listModel = await _modelFactory.PrepareRefreshRunListModelAsync(searchModel);
            return View("~/Plugins/Misc.AeoContentRefresher/Views/ReviewQueue.cshtml", listModel);
        }

        var run = await _refreshRunService.GetRunAsync(runId.Value);
        if (run == null)
            return RedirectToAction(nameof(Review));

        var settings = await LoadSettingsAsync();
        var originalScore = _contentScorer.Score(run.OriginalBody ?? string.Empty, settings);

        var resolvedTone  = run.Tone ?? settings.DefaultTone ?? "Professional";
        var resolvedStyle = run.StylePreset ?? settings.DefaultStyle ?? "Concise";
        var resolvedLevel = run.ReadingLevel ?? settings.DefaultReadingLevel ?? "HighSchool";

        var model = new ReviewModel
        {
            RunId         = run.Id,
            DiffHtml      = await BuildDiffHtmlForRunAsync(run),
            Status        = run.Status,
            FlagsCount    = run.FlagsCount,
            AcceptedCount = run.AcceptedCount,
            RejectedCount = run.RejectedCount,

            OriginalBody  = run.OriginalBody ?? string.Empty,
            ContentType   = run.ContentType ?? string.Empty,
            EntityId      = run.EntityId,
            Tone          = resolvedTone,
            StylePreset   = resolvedStyle,
            ReadingLevel  = resolvedLevel,
            OriginalScore = originalScore,
            AdminEditUrl  = GetAdminEditUrl(run.ContentType, run.EntityId),

            AvailableTones = AeoContentRefresherDefaults.ToneInstructions.All.Keys
                .Select(k => new SelectListItem(k, k, string.Equals(k, resolvedTone, StringComparison.OrdinalIgnoreCase)))
                .ToList(),
            AvailableStyles = AeoContentRefresherDefaults.StyleInstructions.All.Keys
                .Select(k => new SelectListItem(k, k, string.Equals(k, resolvedStyle, StringComparison.OrdinalIgnoreCase)))
                .ToList(),
            AvailableReadingLevels = AeoContentRefresherDefaults.ReadingLevelInstructions.All.Keys
                .Select(k => new SelectListItem(k, k, string.Equals(k, resolvedLevel, StringComparison.OrdinalIgnoreCase)))
                .ToList()
        };

        return View("~/Plugins/Misc.AeoContentRefresher/Views/Review.cshtml", model);
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetRun(int runId)
    {
        var run = await _refreshRunService.GetRunAsync(runId);
        if (run == null)
            return NotFound();

        run.DiffHtml = await BuildDiffHtmlForRunAsync(run);

        var flagDtos = (await _refreshRunService.GetFlagsAsync(runId)).Select(f => new
        {
            f.Id,
            f.FlagKey,
            f.Category,
            f.Phrase,
            f.Suggestion,
            f.EditedSuggestion,
            f.Rationale,
            f.Verdict,
            f.Decision,
            f.QualityScore,
            f.Sentence,
            f.Reason,
            f.KeptWithNote
        });

        return Json(new { success = true, run, diffHtml = run.DiffHtml, flags = flagDtos });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> UpdateFlag([FromBody] UpdateFlagRequest req)
    {
        if (req == null) return BadRequest();
        var customer = await _workContext.GetCurrentCustomerAsync();
        await _refreshRunService.SetFlagDecisionAsync(req.FlagId, req.Decision, customer.Id, req.SuggestionOverride);
        return Json(new { success = true });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Publish)]
    public async Task<IActionResult> PublishRun(int runId)
    {
        var run = await _refreshRunService.GetRunAsync(runId);
        if (run == null)
            return NotFound();

        if (!await AuthorizePublishForContentTypeAsync(run.ContentType))
            return Forbid();

        var settings = await LoadSettingsAsync();
        await _contentRefresherService.PublishRunAsync(runId, new PublishOptions
        {
            AddUpdatedNote = settings.AddUpdatedNote,
            UpdateContentDate = settings.UpdateContentDate
        });

        return Json(new { success = true });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Log()
    {
        var model = await _modelFactory.PrepareRefreshRunSearchModelAsync(new RefreshRunSearchModel());
        return View("~/Plugins/Misc.AeoContentRefresher/Views/Log.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ListRuns(RefreshRunSearchModel searchModel)
    {
        if (searchModel.Length <= 0)
            searchModel.Length = 10;

        var model = await _modelFactory.PrepareRefreshRunListModelAsync(searchModel);
        return Json(model);
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ExportCsv(string statusFilter, string contentTypeFilter, DateTime? dateFromUtc, DateTime? dateToUtc)
    {
        var runs = await _refreshRunService.ListRunsAsync(statusFilter, contentTypeFilter, dateFromUtc, dateToUtc, 0, int.MaxValue);
        var sb = new StringBuilder();
        sb.AppendLine("Id,ContentType,EntityId,Status,Mode,Flags,Accepted,Rejected,CreatedOnUtc,CompletedOnUtc,CustomerId");
        foreach (var r in runs)
            sb.AppendLine(string.Join(',', r.Id, r.ContentType, r.EntityId, r.Status, r.Mode, r.FlagsCount, r.AcceptedCount, r.RejectedCount,
                r.CreatedOnUtc.ToString("o", CultureInfo.InvariantCulture),
                r.CompletedOnUtc?.ToString("o", CultureInfo.InvariantCulture) ?? string.Empty,
                r.CustomerId?.ToString() ?? "Scheduled Task"));

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "aeocr-runs.csv");
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ExportAnalyticsCsv(DateTime? fromDate, DateTime? toDate)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

        var runs = await _refreshRunService.ListRunsAsync(
            null,
            null,
            fromDate,
            toDate,
            0,
            int.MaxValue
        );

        var sb = new StringBuilder();
        sb.AppendLine("Date,Time,ContentType,EntityId,Status,Mode,Flags,Accepted,Rejected,Cost,DurationMs,CustomerId");

        foreach (var r in runs)
        {
            var created = r.CreatedOnUtc;
            sb.AppendLine(string.Join(',',
                created.ToString("yyyy-MM-dd"),
                created.ToString("HH:mm:ss"),
                r.ContentType ?? "—",
                r.EntityId,
                r.Status ?? "—",
                r.Mode ?? "—",
                r.FlagsCount,
                r.AcceptedCount,
                r.RejectedCount,
                r.EstimatedCostUsd.ToString(CultureInfo.InvariantCulture),
                r.DurationMs.ToString(CultureInfo.InvariantCulture),
                r.CustomerId?.ToString() ?? "Scheduled Task"
            ));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"aeocr-analytics-{fromDate?.ToString("yyyyMMdd")}_to_{toDate?.ToString("yyyyMMdd")}.csv");
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Analytics()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var stats = await _analyticsService.GetDashboardStatsAsync(storeScope);

        return View("~/Plugins/Misc.AeoContentRefresher/Views/Analytics.cshtml", stats);
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetCategoryBreakdown()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var model = await _analyticsService.GetCategoryBreakdownAsync(storeScope);
        return Json(model);
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetProviderStats()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var model = await _analyticsService.GetProviderStatsAsync(storeScope);
        return Json(model);
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetTrend(DateTime? fromDate, DateTime? toDate)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var model = await _analyticsService.GetTrendAsync(fromDate, toDate, storeScope);
        return Json(model);
    }

    private async Task<AeoContentRefresherSettings> LoadSettingsAsync()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        return await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
    }

    private static string MaskKey(string encrypted) =>
        string.IsNullOrEmpty(encrypted) ? string.Empty : "••••••••";

    private static bool IsMaskedKey(string? value) =>
        !string.IsNullOrEmpty(value) && value.All(c => c == '•' || c == '*');

    private void ClearInactiveApiKeyModelState(ConfigurationModel model)
    {
        var active = GetActiveApiKeyPropertyName(model.Provider);
        foreach (var name in new[]
                 {
                     nameof(ConfigurationModel.ApiKeyOpenAi),
                     nameof(ConfigurationModel.ApiKeyAnthropic),
                     nameof(ConfigurationModel.ApiKeyPerplexity),
                     nameof(ConfigurationModel.ApiKeyGroq)
                 })
        {
            if (!string.Equals(name, active, StringComparison.Ordinal))
                ModelState.Remove(name);
        }
    }

    private async Task ValidateSelectedProviderApiKeyAsync(ConfigurationModel model, AeoContentRefresherSettings settings)
    {
        var provider = model.Provider?.Trim() ?? "Perplexity";
        var propertyName = GetActiveApiKeyPropertyName(provider);
        var posted = GetPostedApiKey(model, provider);
        var stored = GetStoredApiKey(settings, provider);

        if (!string.IsNullOrEmpty(stored) || (!string.IsNullOrWhiteSpace(posted) && !IsMaskedKey(posted)))
            return;

        var message = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Fields.ApiKey.Required");
        ModelState.AddModelError(propertyName, message);
    }

    private static string GetActiveApiKeyPropertyName(string provider) =>
        provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) => nameof(ConfigurationModel.ApiKeyOpenAi),
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) => nameof(ConfigurationModel.ApiKeyAnthropic),
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) => nameof(ConfigurationModel.ApiKeyGroq),
            _ => nameof(ConfigurationModel.ApiKeyPerplexity)
        };

    private static string? GetPostedApiKey(ConfigurationModel model, string provider) =>
        provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) => model.ApiKeyOpenAi,
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) => model.ApiKeyAnthropic,
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) => model.ApiKeyGroq,
            _ => model.ApiKeyPerplexity
        };

    private static string GetStoredApiKey(AeoContentRefresherSettings settings, string provider) =>
        provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyOpenAi,
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyAnthropic,
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyGroq,
            _ => settings.ApiKeyPerplexity
        };

    private static ConfigurationModel MapSettingsToModel(AeoContentRefresherSettings settings)
    {
        var cats = JsonSerializer.Deserialize<Dictionary<string, bool>>(settings.EnabledCategoriesJson ?? "{}")
                   ?? new Dictionary<string, bool>();

        bool Cat(string k) => !cats.TryGetValue(k, out var on) || on;

        return new ConfigurationModel
        {
            Provider = settings.Provider,
            LlmModel = settings.Model,
            DefaultMode = settings.DefaultMode,
            OlderThanDays = settings.OlderThanDays,
            UpdateContentDate = settings.UpdateContentDate,
            AddUpdatedNote = settings.AddUpdatedNote,
            AuditRetentionDays = settings.AuditRetentionDays,
            MaxItemsPerRun = settings.MaxItemsPerRun,
            ExcludedEntityIds = settings.ExcludedEntityIds,
            EnableBlogPosts = settings.EnableBlogPosts,
            EnableNewsItems = settings.EnableNewsItems,
            EnableTopics = settings.EnableTopics,
            EnableProducts = settings.EnableProducts,
            EnablePastYear = Cat("PastYear"),
            EnableExplicitDate = Cat("ExplicitDate"),
            EnableRelativeTime = Cat("RelativeTime"),
            EnableFuture = Cat("Future"),
            EnableNovelty = Cat("Novelty"),
            EnableQuarterSeason = Cat("QuarterSeason"),
            EnableEvents = Cat("Events"),
            EnableStatPhrases = Cat("StatPhrases"),
            CustomKeywords = settings.CustomKeywords,
            EventKeywords = settings.EventKeywords,
            ScanAllLanguages = settings.ScanAllLanguages,
            ScheduleTaskEnabled = settings.ScheduleTaskEnabled,
            ScheduleIntervalSeconds = settings.ScheduleIntervalSeconds,
            ScheduleContentTypes = settings.ScheduleContentTypes,
            ScheduleMode = settings.ScheduleMode,
            SkipIfBudgetInsufficient = settings.SkipIfBudgetInsufficient,
            // Limits & Safety
            WordCountDeltaCapPct = settings.WordCountDeltaCapPct,
            DailyCostCapUsd = settings.DailyCostCapUsd,
            CostCapConfirmThresholdUsd = settings.CostCapConfirmThresholdUsd,
            CostPer1kInputTokens = settings.CostPer1kInputTokens,
            CostPer1kOutputTokens = settings.CostPer1kOutputTokens,
            // Brand Voice
            BrandVoicePersona = settings.BrandVoicePersona,
            AlwaysSayPhrases = settings.AlwaysSayPhrases,
            NeverSayPhrases = settings.NeverSayPhrases,
            ForbiddenWords = settings.ForbiddenWords,
            BrandKeywords = settings.BrandKeywords,
            DefaultTone = settings.DefaultTone,
            DefaultStyle = settings.DefaultStyle,
            DefaultReadingLevel = settings.DefaultReadingLevel,
            // Prompt templates
            BlogPromptTemplate = settings.BlogPromptTemplate,
            NewsPromptTemplate = settings.NewsPromptTemplate,
            TopicPromptTemplate = settings.TopicPromptTemplate,
            ProductPromptTemplate = settings.ProductPromptTemplate
        };
    }

    private void PrepareConfigureLists(ConfigurationModel model)
    {
        model.AvailableProviders = new List<SelectListItem>
        {
            new("Perplexity", "Perplexity"),
            new("OpenAI", "OpenAI"),
            new("Anthropic", "Anthropic"),
            new("Groq", "Groq")
        };
        model.AvailableModels = LlmModelCatalog.GetSelectList(model.Provider, model.LlmModel);
        model.LlmModelCatalogJson = LlmModelCatalog.ToClientCatalogJson();
        model.AvailableModes = new List<SelectListItem>
        {
            new("Review", "review"),
            new("Auto", "auto")
        };
        model.AvailableTones = AeoContentRefresherDefaults.ToneInstructions.All.Keys
            .Select(k => new SelectListItem(k, k, string.Equals(k, model.DefaultTone, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        model.AvailableStyles = AeoContentRefresherDefaults.StyleInstructions.All.Keys
            .Select(k => new SelectListItem(k, k, string.Equals(k, model.DefaultStyle, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        model.AvailableReadingLevels = AeoContentRefresherDefaults.ReadingLevelInstructions.All.Keys
            .Select(k => new SelectListItem(k, k, string.Equals(k, model.DefaultReadingLevel, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private static IList<SelectListItem> GetContentTypeList() => new List<SelectListItem>
    {
        new("Blog posts", nameof(Domain.Enums.ContentType.BlogPost)),
        new("News", nameof(Domain.Enums.ContentType.NewsItem)),
        new("Topics", nameof(Domain.Enums.ContentType.Topic)),
        new("Products", nameof(Domain.Enums.ContentType.Product))
    };

    private async Task<string> BuildDiffHtmlForRunAsync(RefreshRun run)
    {
        if (!string.IsNullOrWhiteSpace(run.DiffHtml))
            return run.DiffHtml;

        if (string.IsNullOrWhiteSpace(run.OriginalBody))
            return string.Empty;

        var flags = await _refreshRunService.GetFlagsAsync(run.Id);
        if (flags.Count == 0)
            return run.OriginalBody;

        var pairs = flags.Select(f =>
        {
            var contentFlag = new ContentFlag
            {
                Id = f.FlagKey,
                Phrase = f.Phrase,
                Category = f.Category,
                Reason = f.Reason
            };

            var suggestion = f.Verdict?.Equals("update", StringComparison.OrdinalIgnoreCase) == true
                && !string.IsNullOrWhiteSpace(f.Suggestion)
                ? f.Suggestion
                : string.Empty;

            return (contentFlag, suggestion);
        }).ToList();

        return _inlineDiffService.BuildInlineDiffHtml(run.OriginalBody, pairs);
    }

    private async Task<bool> AuthorizePublishForContentTypeAsync(string contentType)
    {
        return contentType switch
        {
            nameof(Domain.Enums.ContentType.BlogPost) => await _permissionService.AuthorizeAsync(StandardPermission.ContentManagement.BLOG_CREATE_EDIT_DELETE),
            nameof(Domain.Enums.ContentType.NewsItem) => await _permissionService.AuthorizeAsync(StandardPermission.ContentManagement.NEWS_CREATE_EDIT_DELETE),
            nameof(Domain.Enums.ContentType.Topic)    => await _permissionService.AuthorizeAsync(StandardPermission.ContentManagement.TOPICS_CREATE_EDIT_DELETE),
            nameof(Domain.Enums.ContentType.Product)  => await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE),
            _                                          => false
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Dashboard KPI + heatmap
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetFreshnessStats()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
        var store = await _storeContext.GetCurrentStoreAsync();
        var lang = await _workContext.GetWorkingLanguageAsync();

        var stats = await _freshnessDashboardService.GetStatsAsync(settings, storeScope, store.Id, lang.Id);

        return Json(new
        {
            monitoredCount = stats.MonitoredCount,
            healthScore = stats.HealthScore,
            healthBands = new { healthy = stats.HealthBands.Healthy, watch = stats.HealthBands.Watch, critical = stats.HealthBands.Critical },
            healthTrendPoints = stats.HealthTrendPoints,
            needsAttentionCount = stats.NeedsAttentionCount,
            criticalCount = stats.CriticalCount,
            watchCount = stats.WatchCount,
            refreshedLast30d = stats.RefreshedLast30d,
            refreshedTrendDelta = stats.RefreshedTrendDelta,
            inReviewCount = stats.InReviewCount,
            estimatedSpendUsd = stats.EstimatedSpendUsd,
            avgCostPerRefreshUsd = stats.AvgCostPerRefreshUsd,
            withinBudget = stats.WithinBudget,
            lastScanCompletedOnUtc = stats.LastScanCompletedOnUtc,
            nextScanSeconds = stats.NextScanSeconds,
            scanStatus = stats.ScanStatus,
            // backward-compatible v3 fields
            staleCount = stats.NeedsAttentionCount,
            activeFlagsCount = stats.CriticalCount + stats.WatchCount,
            refreshed30d = stats.RefreshedLast30d,
            spendUsd30d = stats.EstimatedSpendUsd,
            todaySpendUsd = await _usageEventService.GetTodaySpendAsync(),
            dailyCapUsd = settings.DailyCostCapUsd
        });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetPriorityMatrix()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
        var store = await _storeContext.GetCurrentStoreAsync();
        var lang = await _workContext.GetWorkingLanguageAsync();

        var matrix = await _freshnessDashboardService.GetPriorityMatrixAsync(settings, store.Id, lang.Id);
        return Json(new { points = matrix.Points, byType = matrix.ByType, byAge = matrix.ByAge });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetStaleCandidates()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
        var store = await _storeContext.GetCurrentStoreAsync();
        var lang = await _workContext.GetWorkingLanguageAsync();

        var candidates = await _freshnessDashboardService.GetAttentionCandidatesAsync(settings, store.Id, lang.Id);
        return Json(new { success = true, results = candidates });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetScanSignals()
    {
        var settings = await LoadSettingsAsync();
        return Json(new { signals = _scanSignalService.GetStates(settings) });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Configure)]
    public async Task<IActionResult> SaveScanSignals([FromBody] SaveScanSignalsRequest request)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(storeScope);
        await _scanSignalService.SaveStatesAsync(settings, request?.Signals ?? new List<ScanSignalStateDto>(), storeScope);
        return Json(new { success = true });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> MarkReviewed([FromBody] EntityActionRequest request)
    {
        await _candidateReviewService.MarkReviewedAsync(request.ContentType, request.EntityId);
        return Json(new { success = true });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> DismissCandidate([FromBody] EntityActionRequest request)
    {
        await _dismissService.DismissAsync(request.ContentType, request.EntityId, request.Reason);
        return Json(new { success = true });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    [Obsolete("v4: use GetPriorityMatrix. Retained one release.")]
    public async Task<IActionResult> GetFreshnessHeatmap()
    {
        // Returns { contentType: string, bucket: string, count: int }[]
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var allRuns    = await _refreshRunService.ListRunsAsync(null, null, null, null, 0, int.MaxValue);
        var now        = DateTime.UtcNow;
        var rows       = allRuns.GroupBy(r => new
        {
            r.ContentType,
            Bucket = AgeBucket(now - r.CreatedOnUtc)
        })
        .Select(g => new { g.Key.ContentType, g.Key.Bucket, Count = g.Count() })
        .ToList();

        return Json(rows);
    }

    private static string AgeBucket(TimeSpan age)
    {
        var months = age.TotalDays / 30.4375;
        return months switch
        {
            < 6  => "0-6mo",
            < 12 => "6-12mo",
            < 24 => "1-2yr",
            _    => "2yr+"
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Cost preflight
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> EstimateCost([FromBody] IList<ContentCandidateDto> candidates)
    {
        var settings = await LoadSettingsAsync();
        var totalInput  = 0;
        var totalOutput = 0;

        foreach (var c in candidates ?? Enumerable.Empty<ContentCandidateDto>())
        {
            var provider = _registry.Get(c.ContentType);
            var snapshot = await provider.GetSnapshotAsync(c);
            var words    = snapshot.Body?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length ?? 0;
            // Rough estimate: 1.3 tokens per word input, 0.4 tokens output
            totalInput  += (int)(words * 1.3);
            totalOutput += (int)(words * 0.4);
        }

        var estimatedCostUsd = LlmCostCalculator.EstimateCostUsd(totalInput, totalOutput, settings);
        var todaySpend = await _usageEventService.GetTodaySpendAsync();
        var capBlocked = settings.DailyCostCapUsd > 0 && todaySpend + estimatedCostUsd > settings.DailyCostCapUsd;

        return Json(new
        {
            estimatedCostUsd,
            totalTokens           = totalInput + totalOutput,
            confirmThresholdUsd   = settings.CostCapConfirmThresholdUsd,
            todaySpendUsd         = todaySpend,
            dailyCapUsd           = settings.DailyCostCapUsd,
            budgetExceeded        = capBlocked,
            remainingBudgetUsd    = _budgetService.GetRemainingBudgetUsd(settings, todaySpend)
        });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Dashboard presets
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> SavePreset([FromBody] DashboardPresetRequest req)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var json     = await _genericAttributeService.GetAttributeAsync<string>(
            customer, AeoContentRefresherDefaults.CacheKeys.DashboardPresets, storeId: 0);

        var list = string.IsNullOrEmpty(json)
            ? new List<DashboardPresetDto>()
            : JsonSerializer.Deserialize<List<DashboardPresetDto>>(json) ?? new();

        list.RemoveAll(p => p.Name == req.Name);
        list.Add(new DashboardPresetDto
        {
            Name        = req.Name,
            FiltersJson = req.FiltersJson,
            SavedOnUtc  = DateTime.UtcNow
        });

        await _genericAttributeService.SaveAttributeAsync(
            customer, AeoContentRefresherDefaults.CacheKeys.DashboardPresets,
            JsonSerializer.Serialize(list), storeId: 0);

        return Json(new { success = true });
    }

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> LoadPresets()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var json     = await _genericAttributeService.GetAttributeAsync<string>(
            customer, AeoContentRefresherDefaults.CacheKeys.DashboardPresets, storeId: 0);
        var list = string.IsNullOrEmpty(json)
            ? new List<DashboardPresetDto>()
            : JsonSerializer.Deserialize<List<DashboardPresetDto>>(json) ?? new();
        return Json(list);
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> DeletePreset([FromBody] DashboardPresetRequest req)
    {
        if (req == null) return BadRequest();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var json     = await _genericAttributeService.GetAttributeAsync<string>(
            customer, AeoContentRefresherDefaults.CacheKeys.DashboardPresets, storeId: 0);
        if (!string.IsNullOrEmpty(json))
        {
            var list = JsonSerializer.Deserialize<List<DashboardPresetDto>>(json) ?? new();
            list.RemoveAll(p => p.Name == req.Name);
            await _genericAttributeService.SaveAttributeAsync(
                customer, AeoContentRefresherDefaults.CacheKeys.DashboardPresets,
                JsonSerializer.Serialize(list), storeId: 0);
        }
        return Json(new { success = true });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Snooze
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> Snooze([FromBody] SnoozeRequest req)
    {
        await _snoozeService.SnoozeAsync(req.ContentType, req.EntityId, req.Days > 0 ? req.Days : 30);
        return Json(new { success = true });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Suggestion Studio: per-flag actions
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> RegenerateFlag([FromBody] RegenerateFlagRequest req)
    {
        var flag = await _refreshRunService.GetFlagAsync(req.FlagId);
        if (flag == null) return NotFound();

        var run = await _refreshRunService.GetRunAsync(flag.RunId);
        if (run == null) return NotFound();

        var contentFlag = new ContentFlag
        {
            Id       = flag.FlagKey,
            Category = flag.Category,
            Phrase   = flag.Phrase,
            Sentence = flag.Sentence
        };

        var settings = await LoadSettingsAsync();
        IList<FlagSuggestion> suggestions;
        try
        {
            suggestions = await _llmSuggesterService.SuggestAsync(
                new[] { contentFlag },
                run.ContentType ?? string.Empty,
                run.CreatedOnUtc,
                settings,
                run.Id,
                run.ContentType,
                req.Tone,
                req.Style,
                req.TweakInstruction);
        }
        catch (LlmBudgetExceededException ex)
        {
            return StatusCode(402, new { success = false, budgetExceeded = true, message = ex.Message });
        }

        var sug = suggestions.FirstOrDefault(s => s.Id == flag.FlagKey);
        if (sug?.Verdict == "update" && !string.IsNullOrWhiteSpace(sug.Suggestion))
        {
            flag.EditedSuggestion  = sug.Suggestion;
            flag.TweakInstruction  = req.TweakInstruction;
            await _refreshRunService.UpdateFlagSuggestionAsync(flag.Id, sug.Suggestion);
        }

        return Json(new { success = true, suggestion = sug?.Suggestion, rationale = sug?.Rationale });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GetVariants([FromBody] GetVariantsRequest req)
    {
        var settings = await LoadSettingsAsync();
        IList<FlagVariant> variants;
        try
        {
            variants = await _variantService.GenerateVariantsAsync(
                req.FlagId, req.Count > 0 ? req.Count : 3, req.Tone, req.Style, settings);
        }
        catch (LlmBudgetExceededException ex)
        {
            return StatusCode(402, new { success = false, budgetExceeded = true, message = ex.Message });
        }

        return Json(variants.Select(v => new
        {
            v.Id, v.VariantIndex, v.Suggestion, v.Rationale, v.IsSelected
        }));
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> SelectVariant([FromBody] SelectVariantRequest req)
    {
        if (req == null) return BadRequest();
        await _variantService.SelectVariantAsync(req.VariantId);
        var variants = await _variantService.GetVariantsAsync(req.FlagId);
        var selected = variants.FirstOrDefault(v => v.Id == req.VariantId);
        return Json(new { success = true, suggestion = selected?.Suggestion ?? string.Empty });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> KeepWithNote([FromBody] KeepWithNoteRequest req)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        await _refreshRunService.SetFlagKeptWithNoteAsync(req.FlagId, req.Note, customer.Id);
        return Json(new { success = true });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> UndoDecision([FromBody] UndoDecisionRequest req)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        await _refreshRunService.SetFlagDecisionAsync(req.FlagId, req.PreviousDecision, customer.Id);
        return Json(new { success = true });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Enhanced Publish with run notes
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Publish)]
    public async Task<IActionResult> PublishRunWithNotes([FromBody] PublishWithNotesRequest req)
    {
        var run = await _refreshRunService.GetRunAsync(req.RunId);
        if (run == null) return NotFound();
        if (!await AuthorizePublishForContentTypeAsync(run.ContentType)) return Forbid();

        if (!string.IsNullOrWhiteSpace(req.RunNotes))
        {
            run.RunNotes = req.RunNotes;
            await _refreshRunService.UpdateRunAsync(run);
        }

        var settings = await LoadSettingsAsync();
        await _contentRefresherService.PublishRunAsync(req.RunId, new PublishOptions
        {
            AddUpdatedNote    = req.AddUpdatedNote ?? settings.AddUpdatedNote,
            UpdateContentDate = req.UpdateContentDate ?? settings.UpdateContentDate
        });

        return Json(new { success = true });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Revert a completed run
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Publish)]
    public async Task<IActionResult> RevertRun([FromBody] RevertRunRequest req)
    {
        if (req == null) return BadRequest();
        var targetRunId = req.RunId;
        var targetRun = await _refreshRunService.GetRunAsync(targetRunId);
        if (targetRun == null) return NotFound();
        if (!await AuthorizePublishForContentTypeAsync(targetRun.ContentType)) return Forbid();

        // Snapshot current live content
        var provider = _registry.Get(targetRun.ContentType);
        var candidate = new ContentCandidateDto
        {
            EntityId     = targetRun.EntityId,
            LanguageId   = targetRun.LanguageId,
            ContentField = targetRun.ContentField,
            ContentType  = targetRun.ContentType
        };
        var currentSnapshot = await provider.GetSnapshotAsync(candidate);

        // Create revert run
        var revertRun = new RefreshRun
        {
            ContentType   = targetRun.ContentType,
            EntityId      = targetRun.EntityId,
            LanguageId    = targetRun.LanguageId,
            ContentField  = targetRun.ContentField,
            CustomerId    = (await _workContext.GetCurrentCustomerAsync()).Id,
            Mode          = "revert",
            Status        = "Completed",
            Provider      = targetRun.Provider,
            Model         = targetRun.Model,
            OriginalBody  = currentSnapshot.Body,
            FinalBody     = targetRun.OriginalBody,
            TriggerType   = "Revert",
            Notes         = $"Reverted to run #{targetRunId}",
            CreatedOnUtc  = DateTime.UtcNow,
            CompletedOnUtc = DateTime.UtcNow
        };
        await _refreshRunService.CreateRunAsync(revertRun);

        // Apply the revert
        var settings = await LoadSettingsAsync();
        await provider.PublishAsync(candidate, targetRun.OriginalBody ?? string.Empty,
            new PublishOptions { AddUpdatedNote = false, UpdateContentDate = false });

        return Json(new { success = true, revertRunId = revertRun.Id });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Compare two runs for the same entity
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> CompareRuns(int runId1, int runId2)
    {
        var run1 = await _refreshRunService.GetRunAsync(runId1);
        var run2 = await _refreshRunService.GetRunAsync(runId2);
        if (run1 == null || run2 == null) return NotFound();
        if (run1.EntityId != run2.EntityId || run1.ContentType != run2.ContentType)
            return BadRequest(new { message = "Runs must be for the same entity." });

        var diffHtml = _inlineDiffService.BuildInlineDiffHtml(
            run1.OriginalBody ?? string.Empty,
            new[] { (new ContentFlag { Id = "compare", Phrase = run1.FinalBody ?? string.Empty }, run2.FinalBody ?? string.Empty) }
                .ToList());

        return Json(new { run1Id = runId1, run2Id = runId2, diffHtml });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Studio — multi-variant generation, scoring, quick-edit, apply
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> GenerateStudioVariants([FromBody] GenerateStudioVariantsRequest req)
    {
        if (req == null) return BadRequest();
        var run = await _refreshRunService.GetRunAsync(req.RunId);
        if (run == null) return NotFound();

        try
        {
            var settings = await LoadSettingsAsync();
            var variants = await _contentStudio.GenerateVariantsAsync(
                run, settings, req.VariantTypes, req.Tone, req.Style, req.ReadingLevel);
            return Json(new
            {
                success = true,
                variants = variants.Select(v => new
                {
                    variantType = v.VariantType,
                    label       = v.Label,
                    description = v.Description,
                    body        = v.Body,
                    rationale   = v.Rationale,
                    keyChanges  = v.KeyChanges,
                    score = new
                    {
                        seo         = v.Score.Seo,
                        readability = v.Score.Readability,
                        aeo         = v.Score.Aeo,
                        conversion  = v.Score.Conversion,
                        brand       = v.Score.Brand,
                        overall     = v.Score.Overall
                    }
                })
            });
        }
        catch (LlmBudgetExceededException ex)
        {
            return StatusCode(402, new { success = false, budgetExceeded = true, error = ex.Message });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> ScoreContent([FromBody] ScoreContentRequest req)
    {
        if (req == null) return BadRequest();
        var settings = await LoadSettingsAsync();
        var score    = _contentScorer.Score(req.Html, settings);
        var insights = _contentScorer.GetInsights(req.Html, settings);
        return Json(new
        {
            score = new
            {
                seo         = score.Seo,
                readability = score.Readability,
                aeo         = score.Aeo,
                conversion  = score.Conversion,
                brand       = score.Brand,
                overall     = score.Overall
            },
            insights = insights.Select(i => new
            {
                category = i.Category,
                severity = i.Severity,
                message  = i.Message,
                tip      = i.Tip
            })
        });
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Manage)]
    public async Task<IActionResult> StudioQuickEdit([FromBody] StudioQuickEditRequest req)
    {
        if (req == null) return BadRequest();
        try
        {
            var settings = await LoadSettingsAsync();
            var result = await _contentStudio.QuickEditAsync(req.Text, req.Action, req.Tone, settings, req.RunId);
            return Json(new { success = true, result });
        }
        catch (LlmBudgetExceededException ex)
        {
            return StatusCode(402, new { success = false, budgetExceeded = true, error = ex.Message });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Publish)]
    public async Task<IActionResult> ApplyStudioVariant([FromBody] ApplyStudioVariantRequest req)
    {
        if (req == null) return BadRequest();
        var run = await _refreshRunService.GetRunAsync(req.RunId);
        if (run == null) return NotFound();
        if (!await AuthorizePublishForContentTypeAsync(run.ContentType)) return Forbid();

        if (!string.IsNullOrWhiteSpace(req.RunNotes))
        {
            run.RunNotes = req.RunNotes;
            await _refreshRunService.UpdateRunAsync(run);
        }

        var candidate = new ContentCandidateDto
        {
            EntityId     = run.EntityId,
            LanguageId   = run.LanguageId,
            ContentField = run.ContentField,
            ContentType  = run.ContentType
        };

        try
        {
            var provider = _registry.Get(run.ContentType);
            await provider.PublishAsync(candidate, req.Body, new PublishOptions
            {
                AddUpdatedNote    = req.AddUpdatedNote,
                UpdateContentDate = req.BumpDate
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }

        run.FinalBody       = req.Body;
        run.Status          = "Completed";
        run.CompletedOnUtc  = DateTime.UtcNow;
        await _refreshRunService.UpdateRunAsync(run);

        return Json(new { success = true });
    }

    private static string GetAdminEditUrl(string contentType, int entityId) =>
        contentType switch
        {
            nameof(Domain.Enums.ContentType.BlogPost) => string.Format(AeoContentRefresherDefaults.BlogEditUrl, entityId),
            nameof(Domain.Enums.ContentType.NewsItem) => string.Format(AeoContentRefresherDefaults.NewsEditUrl, entityId),
            nameof(Domain.Enums.ContentType.Topic)    => string.Format(AeoContentRefresherDefaults.TopicEditUrl, entityId),
            nameof(Domain.Enums.ContentType.Product)  => string.Format(AeoContentRefresherDefaults.ProductEditUrl, entityId),
            _                                          => "#"
        };

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Test prompt (Configure → LLM tab)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Configure)]
    public async Task<IActionResult> TestPrompt()
    {
        var fixture = new[]
        {
            new ContentFlag { Id = "f1", Category = "PastYear",  Phrase = "2022",          Sentence = "Launched in 2022." },
            new ContentFlag { Id = "f2", Category = "Future",    Phrase = "upcoming sale", Sentence = "Our upcoming sale starts soon." }
        };

        var settings = await LoadSettingsAsync();

        try
        {
            var suggestions = await _llmSuggesterService.SuggestAsync(
                fixture, "Test Content", DateTime.UtcNow.AddYears(-2), settings);

            return Json(new { success = true, response = string.Join("\n\n",
                suggestions.Select(s => $"[{s.Id}] {s.Verdict}: {s.Suggestion} ({s.Rationale})")) });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, response = ex.Message });
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // ▲ v3 ADDITION — Preview composed prompt (Configure → Prompts tab)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpPost]
    [CheckPermission(AeoContentRefresherDefaults.Permissions.Configure)]
    public IActionResult PreviewPrompt([FromBody] PreviewPromptRequest req)
    {
        var fixture = new List<ContentFlag>
        {
            new() { Id = "f1", Category = "PastYear",     Phrase = "last year",  Sentence = "As we saw last year, our approach changed." },
            new() { Id = "f2", Category = "Future",       Phrase = "upcoming",   Sentence = "Our upcoming product launches include..." }
        };

        var composeReq = new PromptComposerRequest
        {
            ContentType  = req?.ContentType ?? "BlogPost",
            Title        = "Sample Content Title",
            OriginalDate = DateTime.UtcNow.AddMonths(-14),
            Flags        = fixture
        };

        var (system, user) = _promptComposer.Compose(composeReq);
        return Json(new { prompt = system + "\n\n--- USER PROMPT ---\n\n" + user });
    }
}
