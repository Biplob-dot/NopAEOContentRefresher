using System.Text.RegularExpressions;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION</summary>
public class SuggestionQualityScorer : ISuggestionQualityScorer
{
    private static readonly Regex HtmlTagPattern = new(@"<[^>]+>", RegexOptions.Compiled);

    public int Score(string originalPhrase, string suggestion, string keywordWatchlist, string flaggedHtml)
    {
        if (string.IsNullOrWhiteSpace(suggestion))
            return 0;

        int total = 0;

        // Component 1 — non-empty (25 pts)
        total += 25;

        // Component 2 — HTML integrity (25 pts)
        var htmlTokens = ExtractHtmlTokens(flaggedHtml ?? string.Empty);
        if (htmlTokens.Count == 0)
        {
            total += 25;
        }
        else
        {
            int preserved = htmlTokens.Count(t => suggestion.Contains(t, StringComparison.Ordinal));
            total += (int)(25.0 * preserved / htmlTokens.Count);
        }

        // Component 3 — keyword preservation (25 pts)
        var keywords = (keywordWatchlist ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (keywords.Length == 0)
        {
            total += 25;
        }
        else
        {
            int kw = keywords.Count(k => suggestion.Contains(k, StringComparison.OrdinalIgnoreCase));
            total += (int)(25.0 * kw / keywords.Length);
        }

        // Component 4 — word-count delta (25 pts)
        int origWords = CountWords(originalPhrase ?? string.Empty);
        int suggWords = CountWords(suggestion);
        double delta = origWords == 0
            ? 0
            : Math.Abs(suggWords - origWords) / (double)origWords;
        total += delta >= 0.3 ? 0 : (int)(25 * (1 - delta / 0.3));

        return Math.Clamp(total, 0, 100);
    }

    private static List<string> ExtractHtmlTokens(string html)
    {
        return HtmlTagPattern.Matches(html).Select(m => m.Value).ToList();
    }

    private static int CountWords(string text)
    {
        return string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
