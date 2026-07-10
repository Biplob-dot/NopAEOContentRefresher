using System.Text;
using System.Text.Json;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION</summary>
public class PromptComposerService : IPromptComposerService
{
    private const string BaseSystemPrompt = """
You are a content accuracy editor for an e-commerce store. Your job is to review flagged phrases in published content and suggest minimal, factual rewrites that remove time-sensitive language.

RULES:
1. Only rewrite the flagged phrase and the minimum surrounding words necessary for grammatical correctness.
2. Do NOT invent statistics, product names, dates, or facts of any kind.
3. If a phrase is inside a blockquote or is a historical reference clearly marked as such, return verdict "keep".
4. Preserve any HTML tags present in the phrase snippet — do not strip or alter them.
5. Match the locale and tone of the original text.
6. Keep suggestions concise — prefer removing or generalising the stale language over adding new claims.
7. Return ONLY a JSON array. No markdown fences, no explanation text, no trailing commas.

OUTPUT FORMAT (strict):
[
  { "id": "<flag-id>", "verdict": "update|keep", "suggestion": "<rewritten phrase or empty string>", "rationale": "<one sentence explanation>" },
  ...
]

If verdict is "keep", set suggestion to an empty string.
""";

    private readonly AeoContentRefresherSettings _settings;

    public PromptComposerService(AeoContentRefresherSettings settings)
    {
        _settings = settings;
    }

    public (string SystemPrompt, string UserPrompt) Compose(PromptComposerRequest req)
    {
        var systemSb = new StringBuilder(BaseSystemPrompt);

        var tone = req.TonePreset ?? _settings.DefaultTone ?? "Professional";
        var style = req.StylePreset ?? _settings.DefaultStyle ?? "Concise";
        var level = req.ReadingLevel ?? _settings.DefaultReadingLevel ?? "HighSchool";

        systemSb.Append('\n').Append(AeoContentRefresherDefaults.ToneInstructions.Get(tone));
        systemSb.Append('\n').Append(AeoContentRefresherDefaults.StyleInstructions.Get(style));
        systemSb.Append('\n').Append(AeoContentRefresherDefaults.ReadingLevelInstructions.Get(level));

        AppendBrandVoice(systemSb);

        if (_settings.WordCountDeltaCapPct > 0)
            systemSb.Append($"\nWord count of each suggestion must stay within ±{_settings.WordCountDeltaCapPct}% of the original phrase word count.");

        if (!string.IsNullOrWhiteSpace(req.KeywordWatchlist))
            systemSb.Append($"\nSEO keywords to preserve: {req.KeywordWatchlist}");

        if (!string.IsNullOrWhiteSpace(_settings.ForbiddenWords))
            systemSb.Append($"\nForbidden words/phrases (never use): {_settings.ForbiddenWords}");

        if (!string.IsNullOrWhiteSpace(req.TweakInstruction))
            systemSb.Append($"\nAdditional instruction from editor: {req.TweakInstruction}");

        var userPrompt = BuildUserPrompt(req, tone);

        return (systemSb.ToString(), userPrompt);
    }

    private void AppendBrandVoice(StringBuilder sb)
    {
        var hasPersona = !string.IsNullOrWhiteSpace(_settings.BrandVoicePersona);
        var hasAlways  = !string.IsNullOrWhiteSpace(_settings.AlwaysSayPhrases);
        var hasNever   = !string.IsNullOrWhiteSpace(_settings.NeverSayPhrases);
        var hasForbid  = !string.IsNullOrWhiteSpace(_settings.ForbiddenWords);
        var hasKw      = !string.IsNullOrWhiteSpace(_settings.BrandKeywords);

        if (!hasPersona && !hasAlways && !hasNever && !hasForbid && !hasKw)
            return;

        sb.Append("\n\nBRAND VOICE:");
        if (hasPersona) sb.Append($"\nPersona: {_settings.BrandVoicePersona}");
        if (hasAlways)  sb.Append($"\nAlways say: {_settings.AlwaysSayPhrases}");
        if (hasNever)   sb.Append($"\nNever say: {_settings.NeverSayPhrases}");
        if (hasKw)      sb.Append($"\nRequired keywords to preserve: {_settings.BrandKeywords}");
    }

    private string BuildUserPrompt(PromptComposerRequest req, string toneKey)
    {
        var today  = DateTime.UtcNow;
        var months = (int)((today - req.OriginalDate).TotalDays / 30.4375);
        var flagsJson = JsonSerializer.Serialize(
            (req.Flags ?? Array.Empty<ContentFlag>()).Select(f => new
            {
                id       = f.Id,
                category = f.Category,
                phrase   = f.Phrase,
                sentence = f.Sentence
            }));

        var template = GetTemplate(req.ContentType);

        return template
            .Replace("{title}",           req.Title ?? string.Empty)
            .Replace("{originalDate}",    req.OriginalDate.ToString("MMMM yyyy"))
            .Replace("{months}",          months.ToString())
            .Replace("{today}",           today.ToString("MMMM dd, yyyy"))
            .Replace("{flags}",           flagsJson)
            .Replace("{toneInstruction}", AeoContentRefresherDefaults.ToneInstructions.Get(toneKey))
            .Replace("{price}",           req.ProductPrice?.ToString("C") ?? "N/A")
            .Replace("{inStock}",         (req.StockQuantity ?? 0) > 0 ? "Yes" : "No")
            .Replace("{manufacturer}",    req.ManufacturerName ?? "N/A");
    }

    private string GetTemplate(string contentType)
    {
        var custom = contentType switch
        {
            "BlogPost" => _settings.BlogPromptTemplate,
            "NewsItem" => _settings.NewsPromptTemplate,
            "Topic"    => _settings.TopicPromptTemplate,
            "Product"  => _settings.ProductPromptTemplate,
            _          => null
        };

        if (!string.IsNullOrWhiteSpace(custom))
            return custom;

        return contentType == "Product"
            ? AeoContentRefresherDefaults.DefaultProductPromptTemplate
            : AeoContentRefresherDefaults.DefaultBasePromptTemplate;
    }
}
