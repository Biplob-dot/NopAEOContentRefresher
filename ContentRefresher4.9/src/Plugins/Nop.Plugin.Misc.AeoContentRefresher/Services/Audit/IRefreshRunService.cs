using Nop.Core;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;

public interface IRefreshRunService
{
    Task<int> CreateRunAsync(RefreshRun run);
    Task UpdateRunAsync(RefreshRun run);
    Task<RefreshRun> GetRunAsync(int runId);
    Task<IList<RefreshFlag>> GetFlagsAsync(int runId);
    Task<RefreshFlag> GetFlagAsync(int flagId);
    Task<IPagedList<RefreshRun>> ListRunsAsync(string statusFilter, string contentTypeFilter,
        DateTime? dateFromUtc, DateTime? dateToUtc, int pageIndex, int pageSize);
    Task AddFlagsAsync(int runId, IList<RefreshFlag> flags);
    Task SetFlagDecisionAsync(int flagId, string decision, int? customerId, string suggestionOverride = null);
    Task UpdateFlagSuggestionAsync(int flagId, string suggestion);

    // ▲ v3 ADDITION
    Task SetFlagKeptWithNoteAsync(int flagId, string note, int? customerId);
    Task<IList<RefreshRun>> GetRunsByEntityAsync(int entityId, string contentType);
}
