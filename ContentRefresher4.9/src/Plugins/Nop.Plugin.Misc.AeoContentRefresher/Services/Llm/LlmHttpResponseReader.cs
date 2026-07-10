using System.Text.Json;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

internal static class LlmHttpResponseReader
{
    public static LlmCompletionResult FromOpenAiStyleChatCompletion(string json, string systemPrompt, string userPrompt)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
        var (input, output) = TryReadOpenAiUsage(root);

        if (input == 0 && output == 0)
        {
            input = LlmTokenEstimator.EstimateTokens(systemPrompt + userPrompt);
            output = LlmTokenEstimator.EstimateTokens(content);
        }

        return new LlmCompletionResult { Content = content, InputTokens = input, OutputTokens = output };
    }

    public static LlmCompletionResult FromAnthropicMessages(string json, string systemPrompt, string userPrompt)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var content = root.GetProperty("content")[0].GetProperty("text").GetString() ?? string.Empty;
        var (input, output) = TryReadAnthropicUsage(root);

        if (input == 0 && output == 0)
        {
            input = LlmTokenEstimator.EstimateTokens(systemPrompt + userPrompt);
            output = LlmTokenEstimator.EstimateTokens(content);
        }

        return new LlmCompletionResult { Content = content, InputTokens = input, OutputTokens = output };
    }

    private static (int InputTokens, int OutputTokens) TryReadOpenAiUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var usage))
            return (0, 0);

        var input = usage.TryGetProperty("prompt_tokens", out var p) ? p.GetInt32() : 0;
        var output = usage.TryGetProperty("completion_tokens", out var c) ? c.GetInt32() : 0;
        return (input, output);
    }

    private static (int InputTokens, int OutputTokens) TryReadAnthropicUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var usage))
            return (0, 0);

        var input = usage.TryGetProperty("input_tokens", out var i) ? i.GetInt32() : 0;
        var output = usage.TryGetProperty("output_tokens", out var o) ? o.GetInt32() : 0;
        return (input, output);
    }
}
