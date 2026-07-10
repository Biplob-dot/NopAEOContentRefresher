using Nop.Core.Caching;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Content;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;

public class ContentRefresherService : IContentRefresherService
{
    private readonly ILocker _locker;
    private readonly ContentProviderRegistry _registry;
    private readonly IScannerService _scanner;
    private readonly ILlmSuggesterService _llm;
    private readonly IInlineDiffService _diff;
    private readonly IRefreshRunService _runService;
    private readonly ISuggestionQualityScorer _qualityScorer;
    private readonly IUsageEventService _usageEventService;

    public ContentRefresherService(ILocker locker,
        ContentProviderRegistry registry,
        IScannerService scanner,
        ILlmSuggesterService llm,
        IInlineDiffService diff,
        IRefreshRunService runService,
        ISuggestionQualityScorer qualityScorer,
        IUsageEventService usageEventService)
    {
        _locker        = locker;
        _registry      = registry;
        _scanner       = scanner;
        _llm           = llm;
        _diff          = diff;
        _runService    = runService;
        _qualityScorer = qualityScorer;
        _usageEventService = usageEventService;
    }

    public async Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        var merged = new List<ContentCandidateDto>();
        var types = query.ContentTypes?.Any() == true
            ? query.ContentTypes
            : GetEnabledTypes(settings);

        foreach (var typeName in types)
        {
            var provider = _registry.Get(typeName);
            var batch = await provider.FindCandidatesAsync(query, settings);
            merged.AddRange(batch);
            if (merged.Count >= query.Limit)
                break;
        }

        var candidates = merged.Take(query.Limit).ToList();
        return await FilterCandidatesWithFlagsAsync(candidates, settings);
    }

    public async Task<IList<ContentCandidateDto>> FindRawCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        var merged = new List<ContentCandidateDto>();
        var types = query.ContentTypes?.Any() == true
            ? query.ContentTypes
            : GetEnabledTypes(settings);

        foreach (var typeName in types)
        {
            var provider = _registry.Get(typeName);
            var batch = await provider.FindCandidatesAsync(query, settings);
            merged.AddRange(batch);
            if (merged.Count >= query.Limit)
                break;
        }

        return merged.Take(query.Limit).ToList();
    }

    private async Task<IList<ContentCandidateDto>> FilterCandidatesWithFlagsAsync(
        IList<ContentCandidateDto> candidates, AeoContentRefresherSettings settings)
    {
        var filtered = new List<ContentCandidateDto>();
        foreach (var candidate in candidates)
        {
            var provider = _registry.Get(candidate.ContentType);
            var snapshot = await provider.GetSnapshotAsync(candidate);
            if (_scanner.Scan(snapshot.Body, snapshot.LastRelevantDate, settings).Count > 0)
                filtered.Add(candidate);
        }

        return filtered;
    }

    public async Task<RefreshResult> RefreshContentAsync(ContentCandidateDto candidate, AeoContentRefresherSettings settings,
        int? customerId, RefreshMode mode)
    {
        var lockKey = $"AeoCr.Refresh.{candidate.ContentType}.{candidate.EntityId}.{candidate.LanguageId}";
        RefreshResult result = null;

        var acquired = await _locker.PerformActionWithLockAsync(lockKey, TimeSpan.FromMinutes(5), async () =>
        {
            result = await RefreshContentCoreAsync(candidate, settings, customerId, mode);
        });

        if (!acquired || result == null)
            return RefreshResult.InProgress();

        return result;
    }

    public async Task PublishRunAsync(int runId, PublishOptions options)
    {
        var run = await _runService.GetRunAsync(runId)
                    ?? throw new InvalidOperationException($"Run {runId} not found.");

        var flags = await _runService.GetFlagsAsync(runId);
        var accepted = flags
            .Where(f => f.Decision == FlagDecision.Accept.ToString().ToLowerInvariant() || f.Decision == nameof(FlagDecision.Accept))
            .Where(f => !string.IsNullOrWhiteSpace(f.EditedSuggestion ?? f.Suggestion))
            // ▲ v3 — prefer EditedSuggestion (in-place edit) over original LLM Suggestion
            .Select(f => (f.Phrase, Suggestion: f.EditedSuggestion ?? f.Suggestion))
            .ToList();

        var body = run.OriginalBody ?? string.Empty;
        body = _diff.ApplyReplacements(body, accepted);

        if (options.AddUpdatedNote)
            body = _diff.InjectUpdatedNote(body, run.CreatedOnUtc, DateTime.UtcNow);

        var provider = _registry.Get(run.ContentType);
        await provider.PublishAsync(new ContentCandidateDto
        {
            EntityId = run.EntityId,
            LanguageId = run.LanguageId,
            ContentField = run.ContentField,
            ContentType = run.ContentType
        }, body, options);

        run.FinalBody = body;
        // ▲ v3 FIX: AutoApplied transitions to Completed after publish (not stays AutoApplied)
        run.Status = RunStatus.Completed.ToString();
        run.AcceptedCount = flags.Count(f => f.Decision == nameof(FlagDecision.Accept) || f.Decision == FlagDecision.Accept.ToString().ToLowerInvariant());
        run.RejectedCount = flags.Count(f => f.Decision == nameof(FlagDecision.Reject) || f.Decision == FlagDecision.Reject.ToString().ToLowerInvariant());
        run.CompletedOnUtc = DateTime.UtcNow;

        await _runService.UpdateRunAsync(run);
    }

    private async Task<RefreshResult> RefreshContentCoreAsync(ContentCandidateDto candidate, AeoContentRefresherSettings settings,
        int? customerId, RefreshMode mode)
    {
        var provider = _registry.Get(candidate.ContentType);
        var snapshot = await provider.GetSnapshotAsync(candidate);

        var run = new RefreshRun
        {
            ContentType = candidate.ContentType,
            EntityId = candidate.EntityId,
            LanguageId = candidate.LanguageId,
            ContentField = candidate.ContentField ?? "Body",  // ▲ v3 FIX: Default to "Body" if not specified
            CustomerId = customerId,
            Mode = mode == RefreshMode.Auto ? "auto" : "review",
            Status = RunStatus.Pending.ToString(),
            Provider = settings.Provider,
            Model = settings.Model,
            Tone = settings.DefaultTone ?? "Professional",
            StylePreset = settings.DefaultStyle ?? "Concise",
            ReadingLevel = settings.DefaultReadingLevel ?? "HighSchool",
            OriginalBody = snapshot.Body,
            CreatedOnUtc = DateTime.UtcNow
        };

        var runId = await _runService.CreateRunAsync(run);

        try
        {
            var contentFlags = _scanner.Scan(snapshot.Body, snapshot.LastRelevantDate, settings);
            if (contentFlags.Count == 0)
            {
                run.Status = RunStatus.NoFlags.ToString();
                run.FlagsCount = 0;
                run.CompletedOnUtc = DateTime.UtcNow;
                await _runService.UpdateRunAsync(run);
                return new RefreshResult { RunId = runId, FlagsCount = 0 };
            }

            IList<FlagSuggestion> suggestions;
            try
            {
                suggestions = await _llm.SuggestAsync(
                    contentFlags,
                    snapshot.Title,
                    snapshot.LastRelevantDate,
                    settings,
                    runId,
                    candidate.ContentType,
                    run.Tone,
                    run.StylePreset,
                    tweakInstruction: null);
            }
            catch (LlmBudgetExceededException ex)
            {
                run.Status = RunStatus.Failed.ToString();
                run.Notes = ex.Message;
                run.CompletedOnUtc = DateTime.UtcNow;
                await _runService.UpdateRunAsync(run);
                return RefreshResult.BudgetBlocked(ex.Message);
            }
            catch (Exception ex)
            {
                run.Status = RunStatus.Failed.ToString();
                run.Notes = ex.Message;
                run.CompletedOnUtc = DateTime.UtcNow;
                await _runService.UpdateRunAsync(run);
                throw;
            }

            var suggestionById = suggestions.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
            var dbFlags = new List<RefreshFlag>();
            var diffPairs = new List<(ContentFlag Flag, string Suggestion)>();

            foreach (var cf in contentFlags)
            {
                suggestionById.TryGetValue(cf.Id, out var sug);
                var verdict = sug?.Verdict ?? "keep";
                var suggestionText = LlmJsonParser.StripHtml(sug?.Suggestion ?? string.Empty);

                var qualityScore = _qualityScorer.Score(cf.Phrase, suggestionText,
                    settings.BrandKeywords, cf.Phrase);

                dbFlags.Add(new RefreshFlag
                {
                    FlagKey       = cf.Id,
                    Category      = cf.Category,
                    CategoryLabel = cf.CategoryLabel,
                    Phrase        = cf.Phrase,
                    Sentence      = cf.Sentence,
                    Reason        = cf.Reason,
                    Suggestion    = suggestionText,
                    Rationale     = sug?.Rationale ?? string.Empty,
                    Verdict       = verdict,
                    Decision      = FlagDecision.Pending.ToString().ToLowerInvariant(),
                    QualityScore  = qualityScore  // ▲ v3
                });

                if (verdict.Equals("update", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(suggestionText))
                    diffPairs.Add((cf, suggestionText));
                else
                    diffPairs.Add((cf, string.Empty));
            }

            await _runService.AddFlagsAsync(runId, dbFlags);

            run.FlagsCount = dbFlags.Count;
            run.DiffHtml = _diff.BuildInlineDiffHtml(snapshot.Body, diffPairs);
            run.Status = mode == RefreshMode.Auto
                ? RunStatus.AutoApplied.ToString()
                : RunStatus.AwaitingReview.ToString();
            run.EstimatedCostUsd = await _usageEventService.GetRunCostAsync(runId);

            await _runService.UpdateRunAsync(run);

            if (mode == RefreshMode.Auto)
            {
                foreach (var flag in await _runService.GetFlagsAsync(runId))
                {
                    if (flag.Verdict?.Equals("update", StringComparison.OrdinalIgnoreCase) == true &&
                        !string.IsNullOrWhiteSpace(flag.Suggestion))
                    {
                        await _runService.SetFlagDecisionAsync(flag.Id, FlagDecision.Accept.ToString().ToLowerInvariant(), customerId);
                    }
                }

                await PublishRunAsync(runId, new PublishOptions
                {
                    AddUpdatedNote = settings.AddUpdatedNote,
                    UpdateContentDate = settings.UpdateContentDate
                });
            }

            return new RefreshResult { RunId = runId, FlagsCount = dbFlags.Count };
        }
        catch
        {
            if (run.Status == RunStatus.Pending.ToString())
            {
                run.Status = RunStatus.Failed.ToString();
                await _runService.UpdateRunAsync(run);
            }

            throw;
        }
    }

    private static IList<string> GetEnabledTypes(AeoContentRefresherSettings settings)
    {
        var list = new List<string>();
        if (settings.EnableBlogPosts)
            list.Add(nameof(ContentType.BlogPost));
        if (settings.EnableNewsItems)
            list.Add(nameof(ContentType.NewsItem));
        if (settings.EnableTopics)
            list.Add(nameof(ContentType.Topic));
        if (settings.EnableProducts)
            list.Add(nameof(ContentType.Product));
        return list;
    }

    /// <summary>
    /// Count stale content based on configured age threshold
    /// </summary>
    public async Task<int> CountStaleContentAsync(AeoContentRefresherSettings settings, int storeScope, int? limit = null)
    {
        var query = new CandidateQuery
        {
            Limit = limit ?? 500,
            OlderThanDays = settings.OlderThanDays
        };

        // Count unique candidates (group by entity to avoid counting the same item multiple times)
        var candidates = await FindCandidatesAsync(query, settings);
        var uniqueEntityIds = new HashSet<(int, string)>();

        foreach (var c in candidates)
        {
            // Combine StoreId, LanguageId, and ContentType for unique identification
            uniqueEntityIds.Add((c.EntityId, c.ContentType));
        }

        return uniqueEntityIds.Count;
    }
}
