using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public interface IHealthScoreService
{
    int ComputeHealthScore(int qualityScore, IList<FlagChipDto> flags, int ageDays);

    string GetBand(int healthScore);

    decimal ComputePriorityScore(int healthScore, int monthlyVisits, IList<FlagChipDto> flags);
}
