using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Net;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;

public class ContentStudioService : IContentStudioService
{
    private static readonly IReadOnlyDictionary<string, (string Label, string Description, string Instruction)> VariantMeta =
        new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["seo"] = (
                "SEO Optimized",
                "Search-led structure with clear topical coverage",
                "Create the best organic-search version: infer the primary search intent, open with a concise answer, add descriptive H2/H3 headings, cover related subtopics, include natural keyword variants, add internal-link anchor opportunities without fake URLs, and avoid keyword stuffing."),
            ["readability"] = (
                "Easy to Read",
                "Clear, skimmable copy that feels effortless",
                "Create the clearest version: lead with the point, use short paragraphs, active voice, plain language, helpful bullets, transitions, and concrete examples. Make it easy without making it childish."),
            ["aeo"] = (
                "AI & Voice Search",
                "Answer-engine format for AI summaries and voice search",
                "Create the best answer-engine version: start with a direct answer, use question-led H2/H3 headings, include concise FAQ answers, definitions, steps where useful, and snippet-ready sentences that can stand alone."),
            ["conversion"] = (
                "Conversion Focused",
                "Benefit-led copy with confident next steps",
                "Create the strongest conversion version: clarify the value proposition, emphasize outcomes, use second-person language, add honest calls to action, reduce friction, highlight proof only if supported by the source text, and avoid fake urgency."),
            ["brand"] = (
                "Brand Voice",
                "Polished copy aligned to voice, rules, and trust",
                "Create the most brand-safe version: apply the configured persona, include required phrases naturally, avoid forbidden language, keep claims measured, make tone consistent, and improve trust without inventing facts.")
        };

    private readonly IEncryptionService _encryptionService;
    private readonly IContentScorerService _scorer;
    private readonly ILlmBudgetService _budgetService;
    private readonly OpenAiProviderAdapter _openAi;
    private readonly AnthropicProviderAdapter _anthropic;
    private readonly PerplexityProviderAdapter _perplexity;
    private readonly GroqProviderAdapter _groq;

    public ContentStudioService(
        IEncryptionService encryptionService,
        IContentScorerService scorer,
        ILlmBudgetService budgetService,
        OpenAiProviderAdapter openAi,
        AnthropicProviderAdapter anthropic,
        PerplexityProviderAdapter perplexity,
        GroqProviderAdapter groq)
    {
        _encryptionService = encryptionService;
        _scorer            = scorer;
        _budgetService     = budgetService;
        _openAi            = openAi;
        _anthropic         = anthropic;
        _perplexity        = perplexity;
        _groq              = groq;
    }

    public async Task<IList<StudioVariantDto>> GenerateVariantsAsync(
        RefreshRun run,
        AeoContentRefresherSettings settings,
        IList<string> variantTypes,
        string tone,
        string style,
        string readingLevel,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(run?.OriginalBody))
            return new List<StudioVariantDto>();

        settings ??= new AeoContentRefresherSettings();

        var types = (variantTypes?.Count > 0 ? variantTypes : null)
                    ?? new List<string> { "seo", "readability", "aeo", "conversion", "brand" };

        var apiKey = GetApiKey(settings);
        if (string.IsNullOrEmpty(apiKey))
            return ScoreVariants(BuildFallback(types, run, "LLM API key is not configured. Configure an API key to generate provider-backed rewrites."), settings);

        var systemPrompt = BuildSystemPrompt(settings, types, tone, style, readingLevel);
        var userPrompt   = BuildUserPrompt(run);

        LlmCompletionResult completion;
        try
        {
            completion = await CallProviderAsync(settings, run.Id, apiKey, systemPrompt, userPrompt, ct);
        }
        catch (HttpRequestException ex)
        {
            return ScoreVariants(BuildFallback(types, run, BuildProviderFailureMessage(settings, ex)), settings);
        }

        var variants = ParseVariants(completion.Content, types, run);
        return ScoreVariants(variants, settings);
    }

    public async Task<string> QuickEditAsync(string text, string action, string tone,
        AeoContentRefresherSettings settings, int? runId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text ?? string.Empty;

        settings ??= new AeoContentRefresherSettings();

        var apiKey = GetApiKey(settings);
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException("LLM API key is not configured.");

        var (actionInstr, userInstr) = GetQuickEditInstructions(action, tone);
        var model  = GetModelForProvider(settings);
        var provider = (settings.Provider ?? "Perplexity").Trim();

        var systemPrompt = $"""
You are a precision content editor. {actionInstr}

RULES:
- Return ONLY the edited text. No explanations, no quotes, no markdown fences.
- Preserve all HTML tags exactly as provided — do not strip or alter them.
- Do not add or remove significant content unless the action explicitly requires it.
- Match the language, locale, and register of the original text.
""";

        var userPrompt = $"""
{userInstr}

TEXT:
{text}
""";

        var completion = await CallAdapterAsync(settings, runId, provider, apiKey, model, systemPrompt, userPrompt, ct);
        return completion.Content.Trim();
    }

    // ─────────────────────── prompt builders ───────────────────────

    private string BuildSystemPrompt(AeoContentRefresherSettings settings, IList<string> types, string tone, string style, string readingLevel)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
You are a senior content strategist, SEO editor, answer-engine optimization specialist, and conversion copywriter for a professional commerce site.

Your job is not to lightly paraphrase. Produce intelligent, publication-ready rewrites that feel researched, useful, specific, and easy to act on.

Research and reasoning rules:
- First infer the reader's likely intent, objections, buying/research stage, and the missing context in the original.
- If the provider has live web/research capability, use it to enrich topical coverage, but do not cite URLs unless you are confident.
- Never invent prices, awards, inventory, specifications, guarantees, reviews, statistics, certifications, or time-sensitive claims.
- If a fact is not in the original content or brand settings, phrase it generally or omit it.
- Preserve the original meaning, entity, product/topic, and locale.
- Remove stale language and vague filler. Add useful structure, examples, FAQs, and decision help where appropriate.

Output rules:
- Return semantic HTML only inside body: use <h2>, <h3>, <p>, <ul>, <ol>, <li>, and <strong>. Do not use markdown.
- Use one clear H2 near the top, 2-5 useful subsections when content depth allows, and a compact FAQ section for SEO/AEO variants.
- Keep paragraphs short. Avoid walls of text.
- Make every variant materially different and optimized for its selected goal.

""");
        sb.AppendLine("""
You are an expert AI content optimization engine for a professional e-commerce store. Generate optimized rewrites of the provided content.

For EACH requested variant type, produce a COMPLETE, FULL-LENGTH rewrite of the entire content. Never truncate, summarise, or add placeholder text.

Return ONLY a valid JSON object with exactly this structure — no markdown fences, no text before or after:
{
  "variants": [
    {
      "variantType": "<type>",
      "label": "<display name>",
      "description": "<one sentence>",
      "body": "<complete HTML content — never truncated>",
      "rationale": "<2-3 sentences describing the key optimization choices made>",
      "keyChanges": ["Specific change 1", "Specific change 2", "Specific change 3"]
    }
  ]
}
""");

        sb.AppendLine($"Variant types to generate ({types.Count} total): {string.Join(", ", types)}");
        sb.AppendLine();

        foreach (var t in types)
        {
            if (VariantMeta.TryGetValue(t, out var meta))
                sb.AppendLine($"[{t}] {meta.Instruction}");
        }

        var resolvedTone  = (!string.IsNullOrEmpty(tone)         ? tone         : settings.DefaultTone)         ?? "Professional";
        var resolvedStyle = (!string.IsNullOrEmpty(style)        ? style        : settings.DefaultStyle)        ?? "Concise";
        var resolvedLevel = (!string.IsNullOrEmpty(readingLevel) ? readingLevel : settings.DefaultReadingLevel) ?? "HighSchool";

        sb.AppendLine();
        sb.AppendLine(AeoContentRefresherDefaults.ToneInstructions.Get(resolvedTone));
        sb.AppendLine(AeoContentRefresherDefaults.StyleInstructions.Get(resolvedStyle));
        sb.AppendLine(AeoContentRefresherDefaults.ReadingLevelInstructions.Get(resolvedLevel));

        if (!string.IsNullOrWhiteSpace(settings.BrandVoicePersona))
            sb.AppendLine($"\nBrand persona: {settings.BrandVoicePersona}");
        if (!string.IsNullOrWhiteSpace(settings.AlwaysSayPhrases))
            sb.AppendLine($"Always include these phrases naturally: {settings.AlwaysSayPhrases}");
        if (!string.IsNullOrWhiteSpace(settings.NeverSayPhrases))
            sb.AppendLine($"Never use these phrases: {settings.NeverSayPhrases}");
        if (!string.IsNullOrWhiteSpace(settings.ForbiddenWords))
            sb.AppendLine($"Forbidden words (never produce): {settings.ForbiddenWords}");
        if (!string.IsNullOrWhiteSpace(settings.BrandKeywords))
            sb.AppendLine($"Brand/SEO keywords to weave in naturally: {settings.BrandKeywords}");

        if (settings.WordCountDeltaCapPct > 0)
            sb.AppendLine($"\nKeep total word count within ±{settings.WordCountDeltaCapPct}% of the original.");

        sb.AppendLine("If the original is thin or underdeveloped, expand only when it makes the content genuinely more helpful. Do not pad.");

        return sb.ToString();
    }

    private static string BuildUserPrompt(RefreshRun run) =>
        $"""
Content type: {run.ContentType}
Content field: {run.ContentField ?? "Body"}
Original publish date: {run.CreatedOnUtc:yyyy-MM-dd}
Original word count: {CountWords(run.OriginalBody)}

CONTENT TO OPTIMIZE:
{run.OriginalBody}
""";

    // ─────────────────────── LLM dispatch ───────────────────────

    private async Task<LlmCompletionResult> CallProviderAsync(
        AeoContentRefresherSettings settings, int? runId, string apiKey, string systemPrompt, string userPrompt, CancellationToken ct)
    {
        var provider = (settings.Provider ?? "Perplexity").Trim();
        var model    = GetModelForProvider(settings);
        return await CallAdapterAsync(settings, runId, provider, apiKey, model, systemPrompt, userPrompt, ct);
    }

    private async Task<LlmCompletionResult> CallAdapterAsync(
        AeoContentRefresherSettings settings, int? runId, string provider, string apiKey, string model,
        string systemPrompt, string userPrompt, CancellationToken ct)
    {
        var estimate = LlmCostCalculator.EstimateCostUsd(
            LlmTokenEstimator.EstimateTokens(systemPrompt + userPrompt),
            Math.Max(256, LlmTokenEstimator.EstimateTokens(userPrompt)),
            settings);
        await _budgetService.EnsureCanSpendAsync(settings, estimate, ct);

        var completion = provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) =>
                await _openAi.CompleteAsync(apiKey, model, systemPrompt, userPrompt, ct),
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) =>
                await _anthropic.CompleteAsync(apiKey, model, systemPrompt, userPrompt, ct),
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) =>
                await _groq.CompleteAsync(apiKey, model, systemPrompt, userPrompt, ct),
            _ => await _perplexity.CompleteAsync(apiKey, model, systemPrompt, userPrompt, ct)
        };

        await _budgetService.RecordCompletionAsync(runId, settings, provider, model, completion, ct);
        return completion;
    }

    private static string GetModelForProvider(AeoContentRefresherSettings settings)
    {
        var provider = (settings.Provider ?? "Perplexity").Trim();
        return string.IsNullOrWhiteSpace(settings.Model)
            ? LlmModelCatalog.GetDefaultModel(provider)
            : settings.Model.Trim();
    }

    private static string BuildProviderFailureMessage(AeoContentRefresherSettings settings, HttpRequestException ex)
    {
        var provider = string.IsNullOrWhiteSpace(settings.Provider) ? "Perplexity" : settings.Provider.Trim();
        var model = GetModelForProvider(settings);
        var status = ex.StatusCode.HasValue ? $" ({(int)ex.StatusCode.Value} {ex.StatusCode.Value})" : string.Empty;

        return $"{provider} rejected the generation request{status}. Check that the selected model '{model}' is enabled for this API key, billing/access is active, and the saved key belongs to {provider}. The original content is shown as a safe draft.";
    }

    // ─────────────────────── JSON parsing ───────────────────────

    private static IList<StudioVariantDto> ParseVariants(string raw, IList<string> requestedTypes, RefreshRun run)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return BuildFallback(requestedTypes, run);

        try
        {
            var json = raw.Trim();

            // Strip markdown fences
            json = Regex.Replace(json, @"^```(?:json)?\s*", string.Empty, RegexOptions.Multiline).Trim();
            json = Regex.Replace(json, @"\s*```$", string.Empty, RegexOptions.Multiline).Trim();

            // Extract outermost JSON object
            var start = json.IndexOf('{');
            var end   = json.LastIndexOf('}');
            if (start >= 0 && end > start)
                json = json[start..(end + 1)];

            var doc = JsonDocument.Parse(json);
            if (!TryGetProperty(doc.RootElement, "variants", out var variantsEl))
                return BuildFallback(requestedTypes, run);

            var result = new List<StudioVariantDto>();
            foreach (var el in variantsEl.EnumerateArray())
            {
                var vt   = GetStr(el, "variantType");
                var meta = VariantMeta.TryGetValue(vt, out var m) ? m : (Label: vt, Description: vt, Instruction: string.Empty);
                var body = EnsureStudioHtml(GetStr(el, "body"));
                if (string.IsNullOrWhiteSpace(body)) body = run.OriginalBody ?? string.Empty;

                var keyChanges = new List<string>();
                if (TryGetProperty(el, "keyChanges", out var kcEl) && kcEl.ValueKind == JsonValueKind.Array)
                    keyChanges = kcEl.EnumerateArray()
                                     .Select(x => x.GetString() ?? string.Empty)
                                     .Where(s => !string.IsNullOrEmpty(s))
                                     .ToList();

                result.Add(new StudioVariantDto
                {
                    VariantType = vt,
                    Label       = GetStr(el, "label", meta.Label),
                    Description = GetStr(el, "description", meta.Description),
                    Body        = body,
                    Rationale   = GetStr(el, "rationale"),
                    KeyChanges  = keyChanges
                });
            }

            return result.Count > 0 ? result : BuildFallback(requestedTypes, run);
        }
        catch
        {
            return BuildFallback(requestedTypes, run);
        }
    }

    private static IList<StudioVariantDto> BuildFallback(IList<string> types, RefreshRun run, string? rationale = null) =>
        types.Select(t =>
        {
            var meta = VariantMeta.TryGetValue(t, out var m) ? m : (Label: t, Description: t, Instruction: string.Empty);
            var body = BuildHeuristicDraft(t, run);
            return new StudioVariantDto
            {
                VariantType = t,
                Label       = meta.Label,
                Description = meta.Description,
                Body        = body,
                Rationale   = rationale ?? "The LLM response could not be parsed. The original content is shown.",
                KeyChanges  = FallbackChanges(t)
            };
        }).ToList();

    private static string GetStr(JsonElement el, string prop, string fallback = "")
    {
        if (TryGetProperty(el, prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString() ?? fallback;
        return fallback;
    }

    private static bool TryGetProperty(JsonElement el, string prop, out JsonElement value)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in el.EnumerateObject())
            {
                if (string.Equals(item.Name, prop, StringComparison.OrdinalIgnoreCase))
                {
                    value = item.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private IList<StudioVariantDto> ScoreVariants(IList<StudioVariantDto> variants, AeoContentRefresherSettings settings)
    {
        foreach (var v in variants)
        {
            v.Body = EnsureStudioHtml(v.Body);
            if (!string.IsNullOrWhiteSpace(v.Body))
                v.Score = _scorer.Score(v.Body, settings);
        }

        return variants;
    }

    private static string EnsureStudioHtml(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return string.Empty;

        var trimmed = body.Trim();
        if (Regex.IsMatch(trimmed, @"<(h[1-6]|p|ul|ol|li|strong|em|br)\b", RegexOptions.IgnoreCase))
            return trimmed;

        var lines = trimmed.Replace("\r\n", "\n").Split('\n')
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();

        if (lines.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            if (line.StartsWith("### "))
                sb.Append("<h3>").Append(WebUtility.HtmlEncode(line[4..].Trim())).AppendLine("</h3>");
            else if (line.StartsWith("## "))
                sb.Append("<h2>").Append(WebUtility.HtmlEncode(line[3..].Trim())).AppendLine("</h2>");
            else if (line.StartsWith("- ") || line.StartsWith("* "))
                sb.Append("<ul><li>").Append(WebUtility.HtmlEncode(line[2..].Trim())).AppendLine("</li></ul>");
            else
                sb.Append("<p>").Append(WebUtility.HtmlEncode(line)).AppendLine("</p>");
        }

        return sb.ToString().Replace("</ul>\r\n<ul>", "\r\n", StringComparison.Ordinal)
                            .Replace("</ul>\n<ul>", "\n", StringComparison.Ordinal);
    }

    private static string BuildHeuristicDraft(string type, RefreshRun run)
    {
        var source = EnsureStudioHtml(run.OriginalBody ?? string.Empty);
        if (string.IsNullOrWhiteSpace(source))
            return string.Empty;

        var text = StripHtml(run.OriginalBody ?? string.Empty);
        var lead = FirstSentence(text);
        var title = HumanizeTitle(run.ContentType, run.EntityId);
        var sb = new StringBuilder();

        sb.Append("<h2>").Append(WebUtility.HtmlEncode(title)).AppendLine("</h2>");
        if (!string.IsNullOrWhiteSpace(lead))
            sb.Append("<p><strong>").Append(WebUtility.HtmlEncode(lead)).AppendLine("</strong></p>");

        sb.AppendLine(source);

        if (type.Equals("seo", StringComparison.OrdinalIgnoreCase) || type.Equals("aeo", StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine("<h2>Helpful Questions</h2>");
            sb.Append("<h3>What should readers know first?</h3><p>").Append(WebUtility.HtmlEncode(lead.Length > 0 ? lead : "Start with the most relevant details, then compare options and next steps.")).AppendLine("</p>");
            sb.AppendLine("<h3>What is the next best step?</h3><p>Review the details above, compare what matters most to your needs, and continue when you are ready.</p>");
        }

        if (type.Equals("conversion", StringComparison.OrdinalIgnoreCase))
            sb.AppendLine("<h2>Ready to Continue?</h2><p>Explore the details, compare your options, and take the next step with confidence.</p>");

        return sb.ToString();
    }

    private static IList<string> FallbackChanges(string type)
    {
        if (type.Equals("seo", StringComparison.OrdinalIgnoreCase))
            return new List<string> { "Added a clearer heading structure", "Preserved the original facts", "Prepared the draft for provider-backed enrichment" };
        if (type.Equals("aeo", StringComparison.OrdinalIgnoreCase))
            return new List<string> { "Added question-led structure", "Kept answers grounded in source content", "Prepared snippet-friendly sections" };
        if (type.Equals("conversion", StringComparison.OrdinalIgnoreCase))
            return new List<string> { "Added a clearer next step", "Kept claims conservative", "Preserved source meaning" };
        return new List<string> { "Improved draft structure", "Preserved source meaning", "Prepared the draft for provider-backed rewriting" };
    }

    private static string StripHtml(string html) =>
        Regex.Replace(html ?? string.Empty, "<[^>]+>", " ").Trim();

    private static string FirstSentence(string text)
    {
        var clean = Regex.Replace(text ?? string.Empty, @"\s+", " ").Trim();
        if (clean.Length == 0) return string.Empty;
        var match = Regex.Match(clean, @"^(.{40,220}?[.!?])\s");
        return match.Success ? match.Groups[1].Value : clean[..Math.Min(clean.Length, 180)].Trim();
    }

    private static string HumanizeTitle(string contentType, int entityId)
    {
        var type = string.IsNullOrWhiteSpace(contentType)
            ? "Content"
            : Regex.Replace(contentType, "([a-z])([A-Z])", "$1 $2");
        return $"{type} Guide #{entityId}";
    }

    private static int CountWords(string html) =>
        Regex.Split(StripHtml(html), @"\s+").Count(x => !string.IsNullOrWhiteSpace(x));

    // ─────────────────────── quick edit ───────────────────────

    private static (string ActionInstr, string UserInstr) GetQuickEditInstructions(string action, string tone)
    {
        var t = !string.IsNullOrWhiteSpace(tone) ? $" Use a {tone} tone." : string.Empty;
        return (action ?? string.Empty).ToLowerInvariant() switch
        {
            "rewrite"     => ($"Rewrite the text to significantly improve quality and clarity.{t}", "Rewrite this text:"),
            "shorten"     => ($"Shorten by 30-50% without losing key meaning.{t}", "Shorten this text:"),
            "expand"      => ($"Expand with more detail, examples, or supporting context.{t}", "Expand this text:"),
            "humanize"    => ($"Make the text warmer, more conversational, and human.{t}", "Humanize this text:"),
            "improve_seo" => ($"Rewrite to improve SEO: add keywords naturally, active voice, better structure.{t}", "Improve SEO of this text:"),
            "improve_aeo" => ($"Rewrite to directly answer likely user questions, structured for AI search.{t}", "Optimize this text for AI search:"),
            "add_cta"     => ($"Add a compelling and appropriate call-to-action.{t}", "Add a CTA to this text:"),
            "simplify"    => ($"Simplify for a general audience. Replace jargon with plain language.{t}", "Simplify this text:"),
            "fix_grammar" => ("Fix all grammar, punctuation, and spelling errors without changing meaning.", "Fix grammar in this text:"),
            _             => ($"Improve the text quality.{t}", "Improve this text:")
        };
    }

    // ─────────────────────── API key ───────────────────────

    private string GetApiKey(AeoContentRefresherSettings settings)
    {
        var provider  = (settings.Provider ?? "Perplexity").Trim();
        var encrypted = provider switch
        {
            _ when provider.Equals("OpenAI",    StringComparison.OrdinalIgnoreCase) => settings.ApiKeyOpenAi,
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyAnthropic,
            _ when provider.Equals("Groq",      StringComparison.OrdinalIgnoreCase) => settings.ApiKeyGroq,
            _                                                                        => settings.ApiKeyPerplexity
        };
        if (string.IsNullOrEmpty(encrypted)) return string.Empty;
        try { return _encryptionService.DecryptText(encrypted); }
        catch { return string.Empty; }
    }
}
