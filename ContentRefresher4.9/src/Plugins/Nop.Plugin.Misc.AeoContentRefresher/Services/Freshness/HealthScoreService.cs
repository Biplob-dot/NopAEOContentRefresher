using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public class HealthScoreService : IHealthScoreService
{
    public int ComputeHealthScore(int qualityScore, IList<FlagChipDto> flags, int ageDays)
    {
        if (qualityScore > 0)
            return Math.Clamp(qualityScore, 0, 100);

        var penalty = (flags?.Count ?? 0) * 8;
        if (ageDays > 365)
            penalty += 15;
        else if (ageDays > 180)
            penalty += 8;

        foreach (var flag in flags ?? Enumerable.Empty<FlagChipDto>())
        {
            var weight = flag.Weight > 0 ? flag.Weight : 4;
            penalty += weight;
            if (string.Equals(flag.Severity, "red", StringComparison.OrdinalIgnoreCase))
                penalty += 2;
        }

        return Math.Clamp(100 - penalty, 0, 100);
    }

    public string GetBand(int healthScore) =>
        healthScore < 40 ? "critical" : healthScore < 70 ? "watch" : "healthy";

    public decimal ComputePriorityScore(int healthScore, int monthlyVisits, IList<FlagChipDto> flags)
    {
        var severity = (flags ?? Enumerable.Empty<FlagChipDto>()).Sum(f =>
        {
            var w = f.Weight > 0 ? f.Weight : 4;
            return string.Equals(f.Severity, "red", StringComparison.OrdinalIgnoreCase) ? w * 0.5m : w * 0.25m;
        });

        var trafficWeight = 1m + (decimal)Math.Log10(Math.Max(monthlyVisits, 1) + 1);
        return Math.Round((100 - healthScore) * trafficWeight + severity * 5m, 2);
    }
}
