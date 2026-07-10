namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public static class LlmTokenEstimator
{
    public static int EstimateTokens(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        return (int)Math.Ceiling(text.Length / 4.0);
    }

    public static (int InputTokens, int OutputTokens) EstimateFromWordCount(int wordCount) =>
        ((int)(wordCount * 1.3), (int)(wordCount * 0.4));
}
