namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;

public class LlmBudgetExceededException : Exception
{
    public LlmBudgetExceededException(decimal todaySpendUsd, decimal dailyCapUsd, decimal requestedUsd)
        : base($"Daily LLM budget exceeded. Spent ${todaySpendUsd:F4} of ${dailyCapUsd:F2} cap; requested additional ${requestedUsd:F4}.")
    {
        TodaySpendUsd = todaySpendUsd;
        DailyCapUsd = dailyCapUsd;
        RequestedUsd = requestedUsd;
    }

    public decimal TodaySpendUsd { get; }
    public decimal DailyCapUsd { get; }
    public decimal RequestedUsd { get; }
}
