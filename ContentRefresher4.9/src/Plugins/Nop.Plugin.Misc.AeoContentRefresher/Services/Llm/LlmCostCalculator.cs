using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public static class LlmCostCalculator
{
    public static decimal CalculateCost(int inputTokens, int outputTokens, AeoContentRefresherSettings settings)
    {
        if (settings == null)
            return 0;

        return inputTokens / 1000m * settings.CostPer1kInputTokens
               + outputTokens / 1000m * settings.CostPer1kOutputTokens;
    }

    public static decimal EstimateCostUsd(int inputTokens, int outputTokens, AeoContentRefresherSettings settings) =>
        Math.Round(CalculateCost(inputTokens, outputTokens, settings), 6);

    public static (int InputTokens, int OutputTokens) EstimateForRefresh(
        IList<ContentFlag> flags, string? body, string systemPrompt, string userPrompt)
    {
        var flagText = flags == null
            ? string.Empty
            : string.Join(' ', flags.Select(f => $"{f.Phrase} {f.Sentence}"));

        var input = LlmTokenEstimator.EstimateTokens(systemPrompt)
                    + LlmTokenEstimator.EstimateTokens(userPrompt)
                    + LlmTokenEstimator.EstimateTokens(body)
                    + LlmTokenEstimator.EstimateTokens(flagText);

        var output = Math.Max(64, (int)(input * 0.35));
        return (input, output);
    }
}
