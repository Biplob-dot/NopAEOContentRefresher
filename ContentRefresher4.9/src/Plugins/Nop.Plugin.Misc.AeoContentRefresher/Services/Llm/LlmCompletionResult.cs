namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public class LlmCompletionResult
{
    public string Content { get; init; } = string.Empty;
    public int InputTokens { get; init; }
    public int OutputTokens { get; init; }
}
