using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public class LlmSuggesterService : ILlmSuggesterService
{
    private readonly IEncryptionService _encryptionService;
    private readonly IPromptComposerService _promptComposer;
    private readonly ILlmBudgetService _budgetService;
    private readonly OpenAiProviderAdapter _openAi;
    private readonly AnthropicProviderAdapter _anthropic;
    private readonly PerplexityProviderAdapter _perplexity;
    private readonly GroqProviderAdapter _groq;

    public LlmSuggesterService(
        IEncryptionService encryptionService,
        IPromptComposerService promptComposer,
        ILlmBudgetService budgetService,
        OpenAiProviderAdapter openAi,
        AnthropicProviderAdapter anthropic,
        PerplexityProviderAdapter perplexity,
        GroqProviderAdapter groq)
    {
        _encryptionService = encryptionService;
        _promptComposer = promptComposer;
        _budgetService = budgetService;
        _openAi = openAi;
        _anthropic = anthropic;
        _perplexity = perplexity;
        _groq = groq;
    }

    public Task<IList<FlagSuggestion>> SuggestAsync(
        IList<ContentFlag> flags, string title, DateTime originalDate,
        AeoContentRefresherSettings settings, int? runId = null,
        CancellationToken cancellationToken = default)
        => SuggestAsync(flags, title, originalDate, settings, runId, null, null, null, null, cancellationToken);

    public async Task<IList<FlagSuggestion>> SuggestAsync(
        IList<ContentFlag> flags, string title, DateTime originalDate,
        AeoContentRefresherSettings settings, int? runId,
        string contentType, string tone, string style, string tweakInstruction,
        CancellationToken cancellationToken = default)
    {
        if (flags == null || flags.Count == 0)
            return new List<FlagSuggestion>();

        settings ??= new AeoContentRefresherSettings();

        var apiKey = GetApiKey(settings);
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException(
                "LLM API key is not configured. Open plugin configuration and enter an API key.");

        var req = new PromptComposerRequest
        {
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "BlogPost" : contentType,
            Title = title,
            OriginalDate = originalDate,
            Flags = flags,
            TonePreset = tone,
            StylePreset = style,
            TweakInstruction = tweakInstruction
        };

        var (systemPrompt, userPrompt) = _promptComposer.Compose(req);

        var (estInput, estOutput) = LlmCostCalculator.EstimateForRefresh(flags, null, systemPrompt, userPrompt);
        var estimatedCost = LlmCostCalculator.EstimateCostUsd(estInput, estOutput, settings);
        await _budgetService.EnsureCanSpendAsync(settings, estimatedCost, cancellationToken);

        var provider = (settings.Provider ?? "Perplexity").Trim();
        var model = string.IsNullOrWhiteSpace(settings.Model)
            ? LlmModelCatalog.GetDefaultModel(provider)
            : settings.Model.Trim();

        LlmCompletionResult completion;
        try
        {
            completion = await CompleteAsync(provider, apiKey, model, systemPrompt, userPrompt, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"LLM request failed: {ex.Message}", ex);
        }

        await _budgetService.RecordCompletionAsync(runId, settings, provider, model, completion, cancellationToken);

        var suggestions = LlmJsonParser.Parse(completion.Content, flags);

        if (settings.WordCountDeltaCapPct > 0)
        {
            suggestions = await EnforceWordCountCapAsync(
                suggestions, flags, settings, systemPrompt, userPrompt, provider, model, apiKey, runId, cancellationToken);
        }

        return suggestions;
    }

    private async Task<IList<FlagSuggestion>> EnforceWordCountCapAsync(
        IList<FlagSuggestion> suggestions,
        IList<ContentFlag> flags,
        AeoContentRefresherSettings settings,
        string systemPrompt,
        string originalUserPrompt,
        string provider, string model, string apiKey, int? runId,
        CancellationToken ct)
    {
        var capFraction = settings.WordCountDeltaCapPct / 100.0;
        var violators = new List<FlagSuggestion>();

        foreach (var s in suggestions)
        {
            if (s.Verdict != "update" || string.IsNullOrWhiteSpace(s.Suggestion))
                continue;
            var original = flags.FirstOrDefault(f => f.Id == s.Id);
            if (original == null) continue;

            int origWords = CountWords(original.Phrase);
            int suggWords = CountWords(s.Suggestion);
            if (origWords == 0) continue;

            double delta = Math.Abs(suggWords - origWords) / (double)origWords;
            if (delta > capFraction)
                violators.Add(s);
        }

        if (violators.Count == 0)
            return suggestions;

        var violatorIds = violators.Select(v => v.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var retry = flags.Where(f => violatorIds.Contains(f.Id)).ToList();
        var retryUserPrompt = originalUserPrompt +
            $"\n\nIMPORTANT: Each suggestion MUST be within ±{settings.WordCountDeltaCapPct}% word count of the original phrase.";

        var retryEstimate = LlmCostCalculator.EstimateForRefresh(retry, null, systemPrompt, retryUserPrompt);
        await _budgetService.EnsureCanSpendAsync(settings,
            LlmCostCalculator.EstimateCostUsd(retryEstimate.InputTokens, retryEstimate.OutputTokens, settings), ct);

        try
        {
            var retryCompletion = await CompleteAsync(provider, apiKey, model, systemPrompt, retryUserPrompt, ct);
            await _budgetService.RecordCompletionAsync(runId, settings, provider, model, retryCompletion, ct);

            var retrySuggestions = LlmJsonParser.Parse(retryCompletion.Content, retry);
            var retryMap = retrySuggestions.ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);

            var final = suggestions.ToList();
            for (int i = 0; i < final.Count; i++)
            {
                if (!violatorIds.Contains(final[i].Id)) continue;
                if (retryMap.TryGetValue(final[i].Id, out var newSugg))
                    final[i] = newSugg;
                else
                    final[i] = new FlagSuggestion { Id = final[i].Id, Verdict = "keep", Suggestion = string.Empty, Rationale = final[i].Rationale };
            }
            return final;
        }
        catch
        {
            var final = suggestions.ToList();
            for (int i = 0; i < final.Count; i++)
            {
                if (violatorIds.Contains(final[i].Id))
                    final[i] = new FlagSuggestion { Id = final[i].Id, Verdict = "keep", Suggestion = string.Empty, Rationale = final[i].Rationale };
            }
            return final;
        }
    }

    private async Task<LlmCompletionResult> CompleteAsync(string provider, string apiKey, string model,
        string systemPrompt, string userPrompt, CancellationToken cancellationToken) =>
        provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) =>
                await _openAi.CompleteAsync(apiKey, model, systemPrompt, userPrompt, cancellationToken),
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) =>
                await _anthropic.CompleteAsync(apiKey, model, systemPrompt, userPrompt, cancellationToken),
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) =>
                await _groq.CompleteAsync(apiKey, model, systemPrompt, userPrompt, cancellationToken),
            _ => await _perplexity.CompleteAsync(apiKey, model, systemPrompt, userPrompt, cancellationToken)
        };

    private string GetApiKey(AeoContentRefresherSettings settings)
    {
        var provider = settings.Provider ?? string.Empty;
        var encrypted = provider switch
        {
            _ when provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyOpenAi,
            _ when provider.Equals("Anthropic", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyAnthropic,
            _ when provider.Equals("Groq", StringComparison.OrdinalIgnoreCase) => settings.ApiKeyGroq,
            _ => settings.ApiKeyPerplexity
        };
        return string.IsNullOrEmpty(encrypted) ? string.Empty : _encryptionService.DecryptText(encrypted);
    }

    private static int CountWords(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
}
