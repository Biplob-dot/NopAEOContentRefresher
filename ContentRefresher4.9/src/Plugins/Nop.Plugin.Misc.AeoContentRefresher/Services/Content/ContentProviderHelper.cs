using System.Globalization;
using System.Text.RegularExpressions;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

internal static class ContentProviderHelper
{
    private static readonly Regex SystemNameSpacer = new("([a-z])([A-Z])", RegexOptions.Compiled);
    public static HashSet<int> ParseExcludedIds(string csv, IEnumerable<int> queryExcluded = null)
    {
        var set = new HashSet<int>();
        if (!string.IsNullOrWhiteSpace(csv))
        {
            foreach (var token in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                    set.Add(id);
        }

        if (queryExcluded != null)
            foreach (var id in queryExcluded)
                set.Add(id);

        return set;
    }

    public static bool IsOlderThan(DateTime lastDate, int olderThanDays) =>
        olderThanDays > 0 && lastDate <= DateTime.UtcNow.AddDays(-olderThanDays);

    public static bool IsOlderThan(DateTime lastDate, CandidateQuery query, AeoContentRefresherSettings settings)
    {
        var minDays = query.OlderThanDays ?? settings.OlderThanDays;
        var now = DateTime.UtcNow;
        if (minDays > 0 && lastDate > now.AddDays(-minDays))
            return false;
        if (query.MaxAgeDays.HasValue && query.MaxAgeDays.Value > 0 && lastDate < now.AddDays(-query.MaxAgeDays.Value))
            return false;
        return true;
    }

    public static string ResolveDisplayTitle(string localizedTitle, string entityTitle, string systemName)
    {
        if (!string.IsNullOrWhiteSpace(localizedTitle))
            return localizedTitle.Trim();

        if (!string.IsNullOrWhiteSpace(entityTitle))
            return entityTitle.Trim();

        return HumanizeSystemName(systemName);
    }

    public static string HumanizeSystemName(string systemName)
    {
        if (string.IsNullOrWhiteSpace(systemName))
            return "Untitled";

        return SystemNameSpacer.Replace(systemName.Replace('_', ' '), "$1 $2").Trim();
    }
}
