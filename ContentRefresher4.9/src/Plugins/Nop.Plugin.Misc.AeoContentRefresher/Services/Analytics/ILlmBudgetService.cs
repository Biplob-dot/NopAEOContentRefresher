using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

public interface ILlmBudgetService
{
    Task<decimal> GetTodaySpendAsync(CancellationToken cancellationToken = default);

    Task EnsureCanSpendAsync(AeoContentRefresherSettings settings, decimal additionalUsd,
        CancellationToken cancellationToken = default);

    Task RecordCompletionAsync(int? runId, AeoContentRefresherSettings settings, string provider, string model,
        LlmCompletionResult completion, CancellationToken cancellationToken = default);

    decimal GetRemainingBudgetUsd(AeoContentRefresherSettings settings, decimal todaySpendUsd);
}
