using Nop.Plugin.Misc.AeoContentRefresher.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

public interface IAnalyticsService
{
    Task<DashboardStatsModel> GetDashboardStatsAsync(int? storeId = null);
    Task<CategoryBreakdownModel> GetCategoryBreakdownAsync(int? storeId = null);
    Task<ProviderStatsModel> GetProviderStatsAsync(int? storeId = null);
    Task<TrendModel> GetTrendAsync(DateTime? fromDate, DateTime? toDate, int? storeId = null);
}
