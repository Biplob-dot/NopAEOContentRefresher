using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;

public interface IContentScorerService
{
    ContentScoreDto Score(string html, AeoContentRefresherSettings settings);
    IList<ContentInsightDto> GetInsights(string html, AeoContentRefresherSettings settings);
}
