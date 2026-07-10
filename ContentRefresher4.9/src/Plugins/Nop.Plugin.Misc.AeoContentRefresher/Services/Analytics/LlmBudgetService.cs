using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

public class LlmBudgetService : ILlmBudgetService
{
    private readonly IUsageEventService _usageEventService;

    public LlmBudgetService(IUsageEventService usageEventService)
    {
        _usageEventService = usageEventService;
    }

    public async Task<decimal> GetTodaySpendAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _usageEventService.GetTodaySpendAsync();
    }

    public async Task EnsureCanSpendAsync(AeoContentRefresherSettings settings, decimal additionalUsd,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (settings == null || settings.DailyCostCapUsd <= 0)
            return;

        var todaySpend = await GetTodaySpendAsync(cancellationToken);
        if (todaySpend + additionalUsd > settings.DailyCostCapUsd)
            throw new LlmBudgetExceededException(todaySpend, settings.DailyCostCapUsd, additionalUsd);
    }

    public async Task RecordCompletionAsync(int? runId, AeoContentRefresherSettings settings, string provider, string model,
        LlmCompletionResult completion, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (completion == null || settings == null)
            return;

        var cost = LlmCostCalculator.CalculateCost(completion.InputTokens, completion.OutputTokens, settings);
        if (cost <= 0 && completion.InputTokens == 0 && completion.OutputTokens == 0)
            return;

        await _usageEventService.RecordAsync(
            runId ?? 0,
            provider ?? string.Empty,
            model ?? string.Empty,
            completion.InputTokens,
            completion.OutputTokens,
            cost);
    }

    public decimal GetRemainingBudgetUsd(AeoContentRefresherSettings settings, decimal todaySpendUsd)
    {
        if (settings == null || settings.DailyCostCapUsd <= 0)
            return decimal.MaxValue;

        return Math.Max(0, settings.DailyCostCapUsd - todaySpendUsd);
    }
}
