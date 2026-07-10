using Nop.Data;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION</summary>
public class VariantService : IVariantService
{
    private readonly IRepository<RefreshFlag> _flagRepo;
    private readonly IRepository<FlagVariant> _variantRepo;
    private readonly ILlmSuggesterService _llm;
    private readonly IRefreshRunService _runService;

    public VariantService(
        IRepository<RefreshFlag> flagRepo,
        IRepository<FlagVariant> variantRepo,
        ILlmSuggesterService llm,
        IRefreshRunService runService)
    {
        _flagRepo = flagRepo;
        _variantRepo = variantRepo;
        _llm = llm;
        _runService = runService;
    }

    public async Task<IList<FlagVariant>> GenerateVariantsAsync(
        int flagId, int count, string tone, string style, AeoContentRefresherSettings settings,
        CancellationToken ct = default)
    {
        var flag = await _flagRepo.GetByIdAsync(flagId)
            ?? throw new InvalidOperationException($"Flag {flagId} not found.");

        var run = await _runService.GetRunAsync(flag.RunId)
            ?? throw new InvalidOperationException($"Run {flag.RunId} not found.");

        settings ??= new AeoContentRefresherSettings();
        count = Math.Clamp(count, 1, 5);

        var syntheticFlag = new ContentFlag
        {
            Id = flag.FlagKey,
            Category = flag.Category,
            Phrase = flag.Phrase,
            Sentence = flag.Sentence
        };

        var tweakInstruction = $"Generate {count} distinct alternatives. Each must differ meaningfully in phrasing.";

        var suggestions = await _llm.SuggestAsync(
            new[] { syntheticFlag },
            $"Variant generation for flag {flag.FlagKey}",
            run.CreatedOnUtc,
            settings,
            run.Id,
            run.ContentType,
            tone,
            style,
            tweakInstruction,
            ct);

        var existing = await _variantRepo.GetAllAsync(q => q.Where(v => v.FlagId == flagId));
        foreach (var v in existing)
            await _variantRepo.DeleteAsync(v);

        var variants = suggestions.Select((s, i) => new FlagVariant
        {
            FlagId = flagId,
            VariantIndex = i,
            Suggestion = s.Suggestion,
            Rationale = s.Rationale,
            IsSelected = false
        }).ToList();

        foreach (var v in variants)
            await _variantRepo.InsertAsync(v);

        return variants;
    }

    public async Task SelectVariantAsync(int variantId)
    {
        var variant = await _variantRepo.GetByIdAsync(variantId)
            ?? throw new InvalidOperationException($"Variant {variantId} not found.");

        var siblings = await _variantRepo.GetAllAsync(q => q.Where(v => v.FlagId == variant.FlagId));
        foreach (var s in siblings)
        {
            s.IsSelected = false;
            await _variantRepo.UpdateAsync(s);
        }

        variant.IsSelected = true;
        await _variantRepo.UpdateAsync(variant);

        var flag = await _flagRepo.GetByIdAsync(variant.FlagId);
        if (flag != null)
        {
            flag.EditedSuggestion = variant.Suggestion;
            await _flagRepo.UpdateAsync(flag);
        }
    }

    public async Task<IList<FlagVariant>> GetVariantsAsync(int flagId)
    {
        return await _variantRepo.GetAllAsync(q =>
            q.Where(v => v.FlagId == flagId).OrderBy(v => v.VariantIndex));
    }
}
