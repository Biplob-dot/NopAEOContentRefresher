using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

/// <summary>▲ v3 ADDITION — records and queries LLM usage events for cost tracking.</summary>
public interface IUsageEventService
{
    Task RecordAsync(int runId, string provider, string model, int inputTokens, int outputTokens, decimal costUsd);
    Task<decimal> GetTotalCostAsync(DateTime fromUtc, DateTime toUtc);
    Task<decimal> GetTodaySpendAsync();
    Task<decimal> GetRunCostAsync(int runId);
    Task<IList<UsageEvent>> GetRecentAsync(int days = 30);
}
