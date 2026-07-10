using Nop.Core;
using Nop.Data;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;

public class RefreshRunService : IRefreshRunService
{
    private readonly IRepository<RefreshRun> _runRepository;
    private readonly IRepository<RefreshFlag> _flagRepository;

    public RefreshRunService(IRepository<RefreshRun> runRepository, IRepository<RefreshFlag> flagRepository)
    {
        _runRepository  = runRepository;
        _flagRepository = flagRepository;
    }

    public async Task<int> CreateRunAsync(RefreshRun run)
    {
        await _runRepository.InsertAsync(run);
        return run.Id;
    }

    public Task UpdateRunAsync(RefreshRun run) => _runRepository.UpdateAsync(run);

    public async Task<RefreshRun> GetRunAsync(int runId) =>
        await _runRepository.GetByIdAsync(runId);

    public async Task<RefreshFlag> GetFlagAsync(int flagId) =>
        await _flagRepository.GetByIdAsync(flagId);

    public async Task<IList<RefreshFlag>> GetFlagsAsync(int runId) =>
        await _flagRepository.Table.Where(f => f.RunId == runId).OrderBy(f => f.Id).ToListAsync();

    public async Task<IPagedList<RefreshRun>> ListRunsAsync(
        string statusFilter, string contentTypeFilter,
        DateTime? dateFromUtc, DateTime? dateToUtc,
        int pageIndex, int pageSize)
    {
        var query = _runRepository.Table;

        if (!string.IsNullOrWhiteSpace(statusFilter))
            query = query.Where(r => r.Status == statusFilter);
        if (!string.IsNullOrWhiteSpace(contentTypeFilter))
            query = query.Where(r => r.ContentType == contentTypeFilter);
        if (dateFromUtc.HasValue)
            query = query.Where(r => r.CreatedOnUtc >= dateFromUtc.Value);
        if (dateToUtc.HasValue)
            query = query.Where(r => r.CreatedOnUtc <= dateToUtc.Value);

        query = query.OrderByDescending(r => r.CreatedOnUtc);
        return await query.ToPagedListAsync(pageIndex, pageSize);
    }

    public async Task AddFlagsAsync(int runId, IList<RefreshFlag> flags)
    {
        foreach (var flag in flags)
        {
            flag.RunId = runId;
            await _flagRepository.InsertAsync(flag);
        }
    }

    public async Task SetFlagDecisionAsync(
        int flagId, string decision, int? customerId, string suggestionOverride = null)
    {
        var flag = await _flagRepository.GetByIdAsync(flagId);
        if (flag == null) return;

        flag.Decision              = decision;
        flag.DecidedByCustomerId   = customerId;
        flag.DecidedOnUtc          = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(suggestionOverride))
            flag.EditedSuggestion = suggestionOverride;   // ▲ v3 — store in EditedSuggestion

        await _flagRepository.UpdateAsync(flag);
    }

    public async Task UpdateFlagSuggestionAsync(int flagId, string suggestion)
    {
        var flag = await _flagRepository.GetByIdAsync(flagId);
        if (flag == null) return;
        flag.EditedSuggestion = suggestion;  // ▲ v3
        await _flagRepository.UpdateAsync(flag);
    }

    // ▲ v3 ADDITION
    public async Task SetFlagKeptWithNoteAsync(int flagId, string note, int? customerId)
    {
        var flag = await _flagRepository.GetByIdAsync(flagId);
        if (flag == null) return;
        flag.KeptWithNote          = note;
        flag.Decision              = "kept";
        flag.DecidedByCustomerId   = customerId;
        flag.DecidedOnUtc          = DateTime.UtcNow;
        await _flagRepository.UpdateAsync(flag);
    }

    // ▲ v3 ADDITION
    public async Task<IList<RefreshRun>> GetRunsByEntityAsync(int entityId, string contentType)
    {
        return await _runRepository.Table
            .Where(r => r.EntityId == entityId && r.ContentType == contentType)
            .OrderByDescending(r => r.CreatedOnUtc)
            .ToListAsync();
    }
}
