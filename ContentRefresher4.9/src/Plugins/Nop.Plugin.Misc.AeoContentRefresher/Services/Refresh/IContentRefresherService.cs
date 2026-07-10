using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;

public class RefreshResult
{
    public int RunId { get; set; }
    public bool AlreadyInProgress { get; set; }
    public bool BudgetExceeded { get; set; }
    public string Message { get; set; } = string.Empty;
    public int FlagsCount { get; set; }

    public static RefreshResult InProgress() => new() { AlreadyInProgress = true };

    public static RefreshResult BudgetBlocked(string message) => new()
    {
        BudgetExceeded = true,
        Message = message
    };
}

public interface IContentRefresherService
{
    Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings);

    /// <summary>▲ v4 — candidates without scanner flag filter (catalog analysis).</summary>
    Task<IList<ContentCandidateDto>> FindRawCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings);

    Task<RefreshResult> RefreshContentAsync(ContentCandidateDto candidate, AeoContentRefresherSettings settings,
        int? customerId, RefreshMode mode);

    Task PublishRunAsync(int runId, PublishOptions options);

    /// <summary>
    /// Count stale content based on configured age threshold
    /// </summary>
    Task<int> CountStaleContentAsync(AeoContentRefresherSettings settings, int storeScope, int? limit = null);
}
