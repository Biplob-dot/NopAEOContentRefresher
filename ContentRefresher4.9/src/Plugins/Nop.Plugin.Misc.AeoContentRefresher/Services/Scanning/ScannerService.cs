using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;

public class ScannerService : IScannerService
{
    private static readonly string[] RelativeTimePhrases =
    {
        "today", "this week", "this month", "next month", "next week", "recently", "currently",
        "right now", "at present", "as of now", "these days", "this year"
    };

    private static readonly string[] FuturePhrases =
    {
        "upcoming", "soon", "set to launch", "will release", "coming soon", "about to", "will be available"
    };

    private static readonly string[] NoveltyPhrases =
    {
        "brand new", "just launched", "cutting edge", "newly released", "just released", "just announced"
    };

    private static readonly string[] StatPhrases =
    {
        "a recent study", "a recent survey", "recent research", "recent report", "recent data"
    };

    private static readonly string[] BuiltInEvents =
    {
        "black friday", "cyber monday", "ces", "wwdc", "christmas", "thanksgiving", "halloween", "valentine"
    };

    public IList<ContentFlag> Scan(string html, DateTime originalDate, AeoContentRefresherSettings settings)
    {
        if (string.IsNullOrWhiteSpace(html))
            return new List<ContentFlag>();

        settings ??= new AeoContentRefresherSettings();
        var enabledCategories = JsonSerializer.Deserialize<Dictionary<string, bool>>(
            string.IsNullOrWhiteSpace(settings.EnabledCategoriesJson)
                ? AeoContentRefresherDefaults.DefaultEnabledCategoriesJson
                : settings.EnabledCategoriesJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new Dictionary<string, bool>();

        var customKeywords = ParseTokens(settings.CustomKeywords);
        var eventKeywords = ParseTokens(settings.EventKeywords);
        foreach (var e in BuiltInEvents)
            eventKeywords.Add(e);

        bool CategoryEnabled(string category) =>
            !enabledCategories.TryGetValue(category, out var on) || on;

        var mapper = new HtmlToTextMapper(html);
        var plain = mapper.PlainText;
        var raw = new List<(ContentFlag Flag, int PlainIndex)>();
        var currentYear = DateTime.UtcNow.Year;

        if (CategoryEnabled("PastYear"))
            MatchRegex(raw, mapper, html, plain, @"\b(19\d{2}|20\d{2})\b", "PastYear", "Past year",
                m => int.TryParse(m.Value, out var y) && y < currentYear && y >= 1990,
                originalDate);

        if (CategoryEnabled("ExplicitDate"))
        {
            MatchRegex(raw, mapper, html, plain,
                @"\b(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+\d{1,2},?\s+\d{4}\b",
                "ExplicitDate", "Explicit date", null, originalDate);
            MatchRegex(raw, mapper, html, plain, @"\b\d{4}-\d{2}-\d{2}\b", "ExplicitDate", "Explicit date", null, originalDate);
            MatchRegex(raw, mapper, html, plain, @"\b\d{1,2}/\d{1,2}/\d{4}\b", "ExplicitDate", "Explicit date", null, originalDate);
        }

        if (CategoryEnabled("RelativeTime"))
            MatchPhrases(raw, mapper, html, plain, RelativeTimePhrases, "RelativeTime", "Relative time", originalDate);

        if (CategoryEnabled("Future"))
            MatchPhrases(raw, mapper, html, plain, FuturePhrases, "Future", "Future tense", originalDate);

        if (CategoryEnabled("Novelty"))
        {
            MatchPhrases(raw, mapper, html, plain, NoveltyPhrases, "Novelty", "Novelty language", originalDate);
            MatchRegex(raw, mapper, html, plain, @"\bnew\s+\w+\b", "Novelty", "Novelty language", null, originalDate);
        }

        if (CategoryEnabled("QuarterSeason"))
        {
            MatchRegex(raw, mapper, html, plain, @"\bQ[1-4]\s+\d{4}\b", "QuarterSeason", "Quarter / season", null, originalDate);
            MatchRegex(raw, mapper, html, plain,
                @"\b(spring|summer|fall|autumn|winter)\s+\d{4}\b", "QuarterSeason", "Quarter / season", null, originalDate);
            MatchRegex(raw, mapper, html, plain, @"\bthis\s+(spring|summer|fall|autumn|winter)\b", "QuarterSeason", "Quarter / season", null, originalDate);
        }

        if (CategoryEnabled("Events"))
            MatchPhrases(raw, mapper, html, plain, eventKeywords.ToArray(), "Events", "Event reference", originalDate);

        if (CategoryEnabled("StatPhrases"))
        {
            MatchPhrases(raw, mapper, html, plain, StatPhrases, "StatPhrases", "Statistic phrase", originalDate);
            MatchRegex(raw, mapper, html, plain, @"\ba\s+\d{4}\s+survey\b", "StatPhrases", "Statistic phrase", null, originalDate);
        }

        if (CategoryEnabled("CustomKeywords") || customKeywords.Count > 0)
            MatchPhrases(raw, mapper, html, plain, customKeywords.ToArray(), "CustomKeywords", "Custom keyword", originalDate);

        var deduped = raw
            .GroupBy(x => $"{x.Flag.Category}|{x.Flag.Phrase}|{GetSentencePrefix(x.Flag.Sentence)}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(x => x.Flag.Offset).First().Flag)
            .OrderBy(f => f.Offset)
            .ToList();

        for (var i = 0; i < deduped.Count; i++)
            deduped[i].Id = $"f{i + 1}";

        return deduped;
    }

    private static HashSet<string> ParseTokens(string csv)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(csv))
            return set;

        foreach (var part in csv.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            set.Add(part);

        return set;
    }

    private static string GetSentencePrefix(string sentence) =>
        string.IsNullOrEmpty(sentence) ? string.Empty : sentence.Length <= 40 ? sentence : sentence[..40];

    private static void MatchPhrases(List<(ContentFlag, int)> raw, HtmlToTextMapper mapper, string html, string plain,
        string[] phrases, string category, string label, DateTime originalDate)
    {
        foreach (var phrase in phrases)
        {
            if (string.IsNullOrWhiteSpace(phrase))
                continue;

            var idx = 0;
            while ((idx = plain.IndexOf(phrase, idx, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                // Require word boundaries — skip if the match is inside a larger word
                var beforeBound = idx == 0 || !char.IsLetterOrDigit(plain[idx - 1]);
                var afterBound  = idx + phrase.Length >= plain.Length || !char.IsLetterOrDigit(plain[idx + phrase.Length]);
                if (beforeBound && afterBound)
                    AddMatch(raw, mapper, html, plain, idx, phrase.Length, category, label, originalDate);

                idx += phrase.Length;
            }
        }
    }

    private static void MatchRegex(List<(ContentFlag, int)> raw, HtmlToTextMapper mapper, string html, string plain,
        string pattern, string category, string label, Func<Match, bool> filter, DateTime originalDate)
    {
        foreach (Match match in Regex.Matches(plain, pattern, RegexOptions.IgnoreCase))
        {
            if (filter != null && !filter(match))
                continue;

            AddMatch(raw, mapper, html, plain, match.Index, match.Length, category, label, originalDate);
        }
    }

    private static void AddMatch(List<(ContentFlag, int)> raw, HtmlToTextMapper mapper, string html, string plain,
        int plainIndex, int length, string category, string label, DateTime originalDate)
    {
        var htmlOffset = mapper.ToHtmlOffset(plainIndex);
        if (HtmlToTextMapper.IsInsideHtmlAttribute(html, htmlOffset))
            return;

        var phraseLen = Math.Min(length, html.Length - htmlOffset);
        if (phraseLen <= 0)
            return;

        var phraseInHtml = html.Substring(htmlOffset, phraseLen);
        raw.Add((new ContentFlag
        {
            Category = category,
            CategoryLabel = label,
            Phrase = phraseInHtml,
            Sentence = ExtractSentence(plain, plainIndex),
            Offset = htmlOffset,
            Reason = $"Detected {label.ToLower(CultureInfo.InvariantCulture)} in content older than {originalDate:MMMM yyyy}."
        }, plainIndex));
    }

    private static string ExtractSentence(string plain, int index)
    {
        var start = index;
        while (start > 0 && plain[start - 1] != '.' && plain[start - 1] != '!' && plain[start - 1] != '?')
            start--;

        var end = index;
        while (end < plain.Length && plain[end] != '.' && plain[end] != '!' && plain[end] != '?')
            end++;

        if (end < plain.Length)
            end++;

        return plain.Substring(start, Math.Max(0, end - start)).Trim();
    }
}
