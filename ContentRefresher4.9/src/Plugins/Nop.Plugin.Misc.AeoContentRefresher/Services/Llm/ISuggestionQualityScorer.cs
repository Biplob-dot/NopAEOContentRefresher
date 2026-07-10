namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION — cheap heuristic quality score 0–100 for an LLM suggestion.</summary>
public interface ISuggestionQualityScorer
{
    int Score(string originalPhrase, string suggestion, string keywordWatchlist, string flaggedHtml);
}
