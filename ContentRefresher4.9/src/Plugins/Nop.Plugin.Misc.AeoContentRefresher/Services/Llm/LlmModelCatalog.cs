using Microsoft.AspNetCore.Mvc.Rendering;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public static class LlmModelCatalog
{
    public sealed record ModelOption(string Id, string Label);

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<ModelOption>> Catalog =
        new Dictionary<string, IReadOnlyList<ModelOption>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Perplexity"] =
            [
                new("sonar", "Sonar (fast online)"),
                new("sonar-pro", "Sonar Pro (online)"),
                new("sonar-reasoning-pro", "Sonar Reasoning Pro (default)"),
                new("sonar-reasoning", "Sonar Reasoning")
            ],
            ["OpenAI"] =
            [
                new("gpt-4o", "GPT-4o"),
                new("gpt-4o-mini", "GPT-4o Mini"),
                new("gpt-4.1", "GPT-4.1"),
                new("gpt-4.1-mini", "GPT-4.1 Mini"),
                new("o3-mini", "o3-mini (reasoning)")
            ],
            ["Anthropic"] =
            [
                new("claude-sonnet-4-20250514", "Claude Sonnet 4"),
                new("claude-3-5-sonnet-20241022", "Claude 3.5 Sonnet"),
                new("claude-3-5-haiku-20241022", "Claude 3.5 Haiku")
            ],
            ["Groq"] =
            [
                new("llama-3.3-70b-versatile", "Llama 3.3 70B Versatile (default)"),
                new("llama-3.1-70b-versatile", "Llama 3.1 70B Versatile"),
                new("llama-3.1-8b-instant", "Llama 3.1 8B Instant"),
                new("openai/gpt-oss-120b", "OpenAI GPT-OSS 120B"),
                new("openai/gpt-oss-20b", "OpenAI GPT-OSS 20B"),
                new("mixtral-8x7b-32768", "Mixtral 8x7B"),
                new("gemma2-9b-it", "Gemma 2 9B")
            ]
        };

    private static readonly IReadOnlyDictionary<string, string> DefaultModelByProvider =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Perplexity"] = "sonar-reasoning-pro",
            ["OpenAI"] = "gpt-4o-mini",
            ["Anthropic"] = "claude-3-5-sonnet-20241022",
            ["Groq"] = "llama-3.3-70b-versatile"
        };

    public static string GetDefaultModel(string provider) =>
        DefaultModelByProvider.TryGetValue(provider ?? string.Empty, out var model)
            ? model
            : DefaultModelByProvider["Perplexity"];

    public static IReadOnlyList<ModelOption> GetModels(string provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
            return Catalog["Perplexity"];

        return Catalog.TryGetValue(provider.Trim(), out var models)
            ? models
            : Catalog["Perplexity"];
    }

    public static IList<SelectListItem> GetSelectList(string provider, string selectedModel)
    {
        var items = GetModels(provider)
            .Select(m => new SelectListItem(m.Label, m.Id))
            .ToList();

        if (!string.IsNullOrWhiteSpace(selectedModel)
            && items.All(i => !string.Equals(i.Value, selectedModel, StringComparison.OrdinalIgnoreCase)))
        {
            items.Insert(0, new SelectListItem($"{selectedModel} (saved custom)", selectedModel));
        }

        return items;
    }

    public static string ToClientCatalogJson() =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            defaults = DefaultModelByProvider,
            models = Catalog.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Select(m => new { id = m.Id, label = m.Label }).ToArray())
        });
}
