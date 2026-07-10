using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.ScheduleTasks;
using Nop.Services.Stores;

namespace Nop.Plugin.Misc.AeoContentRefresher.ScheduleTasks;

public class AutoRefreshScheduleTask : IScheduleTask
{
    private readonly ISettingService _settingService;
    private readonly IStoreService _storeService;
    private readonly IContentRefresherService _contentRefresherService;
    private readonly ILlmBudgetService _budgetService;
    private readonly ILogger _logger;

    public AutoRefreshScheduleTask(ISettingService settingService,
        IStoreService storeService,
        IContentRefresherService contentRefresherService,
        ILlmBudgetService budgetService,
        ILogger logger)
    {
        _settingService = settingService;
        _storeService = storeService;
        _contentRefresherService = contentRefresherService;
        _budgetService = budgetService;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        var stores = await _storeService.GetAllStoresAsync();
        foreach (var store in stores)
        {
            var settings = await _settingService.LoadSettingAsync<AeoContentRefresherSettings>(store.Id);
            if (!settings.ScheduleTaskEnabled)
                continue;

            if (settings.SkipIfBudgetInsufficient && settings.DailyCostCapUsd > 0)
            {
                var todaySpend = await _budgetService.GetTodaySpendAsync();
                if (todaySpend >= settings.DailyCostCapUsd)
                {
                    await _logger.InformationAsync(
                        $"AEO Content Refresher: skipped store {store.Id} — daily budget cap reached (${todaySpend:F4} / ${settings.DailyCostCapUsd:F2}).");
                    continue;
                }
            }

            var types = (settings.ScheduleContentTypes ?? "BlogPost")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            var mode = settings.ScheduleMode?.Equals("auto", StringComparison.OrdinalIgnoreCase) == true
                ? RefreshMode.Auto
                : RefreshMode.Review;

            var query = new CandidateQuery
            {
                StoreId = store.Id,
                ContentTypes = types,
                Limit = settings.MaxItemsPerRun
            };

            var candidates = await _contentRefresherService.FindCandidatesAsync(query, settings);
            await _logger.InformationAsync($"AEO Content Refresher: schedule started for store {store.Id}, {candidates.Count} candidates.");

            foreach (var candidate in candidates.Take(settings.MaxItemsPerRun))
            {
                try
                {
                    if (settings.DailyCostCapUsd > 0)
                    {
                        var todaySpend = await _budgetService.GetTodaySpendAsync();
                        if (todaySpend >= settings.DailyCostCapUsd)
                        {
                            await _logger.InformationAsync(
                                $"AEO Content Refresher: stopping store {store.Id} — daily budget cap reached.");
                            break;
                        }
                    }

                    var result = await _contentRefresherService.RefreshContentAsync(candidate, settings, customerId: null, mode);
                    if (result.BudgetExceeded)
                    {
                        await _logger.WarningAsync(
                            $"AEO Content Refresher: budget cap reached for store {store.Id} — {result.Message}");
                        break;
                    }
                }
                catch (Exception ex)
                {
                    await _logger.ErrorAsync($"AEO Content Refresher: failed for {candidate.ContentType} #{candidate.EntityId}", ex);
                }
            }

            await _logger.InformationAsync($"AEO Content Refresher: schedule finished for store {store.Id}.");
        }
    }
}
