using System.Text.RegularExpressions;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;

public class ContentScorerService : IContentScorerService
{
    private static readonly Regex TagRegex       = new(@"<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex SentenceRegex  = new(@"[.!?]+\s+", RegexOptions.Compiled);
    private static readonly Regex HeadingRegex   = new(@"<h[1-6][\s>]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ListRegex      = new(@"<[uo]l[\s>]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex QuestionRegex  = new(@"\?", RegexOptions.Compiled);
    private static readonly Regex ParagraphRegex = new(@"<p[\s>]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] CtaWords        = { "buy", "order", "shop", "get", "try", "start", "discover", "explore", "grab", "claim", "download", "sign up", "subscribe", "book", "reserve" };
    private static readonly string[] UrgencyWords    = { " now", "today", "limited", "hurry", "last chance", "exclusive", "only", " sale", "save", " off" };
    private static readonly string[] BenefitWords    = { "save", "improve", "boost", "gain", "achieve", "effortless", "easy", "simple", "fast", "quick", "proven", "guaranteed" };
    private static readonly string[] SocialProofWords = { "review", "rating", "customer", "testimonial", "trusted", "award", "certified", "verified", "popular", "bestseller" };
    private static readonly string[] PassiveIndicators = { " is being ", " was ", " were ", " has been ", " have been ", " had been ", " will be ", " would be " };
    private static readonly string[] DefinitionPatterns = { " is ", " are ", " means ", " refers to ", " defined as " };
    private static readonly string[] HowToPatterns = { "how to", " step ", " steps", " guide", " tutorial", " instructions" };

    public ContentScoreDto Score(string html, AeoContentRefresherSettings settings)
    {
        if (string.IsNullOrWhiteSpace(html))
            return new ContentScoreDto();

        var text = StripHtml(html).ToLowerInvariant();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return new ContentScoreDto
        {
            Seo         = ScoreSeo(html, text, words, settings),
            Readability = ScoreReadability(html, text, words),
            Aeo         = ScoreAeo(html, text, words),
            Conversion  = ScoreConversion(text),
            Brand       = ScoreBrand(text, settings)
        };
    }

    public IList<ContentInsightDto> GetInsights(string html, AeoContentRefresherSettings settings)
    {
        var insights = new List<ContentInsightDto>();
        if (string.IsNullOrWhiteSpace(html))
            return insights;

        var text = StripHtml(html).ToLowerInvariant();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;

        // Word count / thin content
        if (wordCount < 150)
            insights.Add(Insight("seo", "error", $"Very thin content ({wordCount} words). Aim for 300+ words.", "Expand with additional context, FAQs, or supporting details."));
        else if (wordCount < 300)
            insights.Add(Insight("seo", "warning", $"Content is short ({wordCount} words). Consider expanding to 300+.", "Add a FAQ section, more examples, or supporting context."));
        else if (wordCount > 3500)
            insights.Add(Insight("readability", "info", $"Long content ({wordCount} words). Consider adding a summary or TL;DR.", "Add a summary box at the top or break into multiple pages."));

        // Headings
        if (!HeadingRegex.IsMatch(html))
            insights.Add(Insight("seo", "error", "No headings found. Structure content with H2/H3 tags.", "Add descriptive subheadings every 200-300 words."));

        // Lists
        if (!ListRegex.IsMatch(html) && wordCount > 300)
            insights.Add(Insight("readability", "info", "No lists detected. Bullet points improve scannability.", "Convert any enumerable items into bulleted or numbered lists."));

        // Questions (AEO signal)
        if (!text.Contains('?') && wordCount > 200)
            insights.Add(Insight("aeo", "info", "No questions found. Question headings boost AI search visibility.", "Add question-based H2/H3s or a FAQ section at the bottom."));

        // CTAs
        if (!CtaWords.Any(w => text.Contains(w)))
            insights.Add(Insight("conversion", "warning", "No call-to-action detected.", "Add a CTA like 'Shop now', 'Get started', or 'Learn more'."));

        // Passive voice
        var passiveCount = PassiveIndicators.Sum(p => CountOccurrences(text, p));
        if (passiveCount > 4)
            insights.Add(Insight("readability", "info", $"{passiveCount} passive constructions detected. Active voice reads better.", "Rewrite passive sentences to active voice (e.g., 'was created by' → 'created')."));

        // Brand keywords
        var brandKws = SplitSetting(settings?.BrandKeywords);
        foreach (var kw in brandKws)
        {
            if (!text.Contains(kw.ToLowerInvariant()))
                insights.Add(Insight("brand", "info", $"Brand keyword '{kw}' not found.", "Naturally work this keyword into a heading or early paragraph."));
        }

        // Forbidden words
        var forbidden = SplitSetting(settings?.ForbiddenWords);
        foreach (var fw in forbidden)
        {
            if (text.Contains(fw.ToLowerInvariant()))
                insights.Add(Insight("brand", "error", $"Forbidden word/phrase '{fw}' detected.", "Remove or replace this term immediately."));
        }

        // Never-say phrases
        var neverSay = SplitSetting(settings?.NeverSayPhrases);
        foreach (var phrase in neverSay)
        {
            if (text.Contains(phrase.ToLowerInvariant()))
                insights.Add(Insight("brand", "error", $"Never-say phrase '{phrase}' detected.", "Replace with approved language."));
        }

        // Positive signals
        var score = Score(html, settings);
        if (score.Seo >= 75)
            insights.Add(Insight("seo", "success", "Strong SEO structure — headings, keywords, and content depth look good.", string.Empty));
        if (score.Readability >= 75)
            insights.Add(Insight("readability", "success", "Content is clear and readable.", string.Empty));
        if (score.Aeo >= 65)
            insights.Add(Insight("aeo", "success", "Content is well-structured for AI/voice search answers.", string.Empty));

        return insights;
    }

    // ─────────────────────── private scorers ───────────────────────

    private static int ScoreSeo(string html, string text, string[] words, AeoContentRefresherSettings settings)
    {
        var score = 0;
        var wordCount = words.Length;

        if (HeadingRegex.IsMatch(html))     score += 20;
        if (ListRegex.IsMatch(html))        score += 10;
        if (text.Contains('?'))             score += 10;
        if (ParagraphRegex.IsMatch(html) && Regex.Matches(html, @"<p[\s>]", RegexOptions.IgnoreCase).Count >= 3) score += 10;

        score += wordCount switch
        {
            < 100  => 0,
            < 300  => 5,
            < 600  => 15,
            < 2500 => 20,
            _      => 12
        };

        var brandKws = SplitSetting(settings?.BrandKeywords);
        if (brandKws.Count == 0)
        {
            score += 30;
        }
        else
        {
            var found = brandKws.Count(kw => text.Contains(kw.ToLowerInvariant()));
            score += (int)((double)found / brandKws.Count * 30);
        }

        return Math.Clamp(score, 0, 100);
    }

    private static int ScoreReadability(string html, string text, string[] words)
    {
        var wordCount = words.Length;
        if (wordCount == 0) return 0;
        var score = 0;

        var sentences = SentenceRegex.Split(text).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        var avgWords  = (double)wordCount / Math.Max(sentences.Length, 1);

        score += avgWords switch
        {
            <= 12 => 30,
            <= 18 => 25,
            <= 24 => 15,
            <= 30 => 5,
            _     => 0
        };

        var shortWordRatio = (double)words.Count(w => w.Length <= 5) / wordCount;
        score += shortWordRatio switch
        {
            >= 0.65 => 25,
            >= 0.55 => 18,
            >= 0.45 => 10,
            _       => 0
        };

        if (ListRegex.IsMatch(html))  score += 15;
        if (HeadingRegex.IsMatch(html)) score += 10;

        var passive = PassiveIndicators.Sum(p => CountOccurrences(text, p));
        score += passive switch { 0 => 20, <= 2 => 14, <= 4 => 7, _ => 0 };

        return Math.Clamp(score, 0, 100);
    }

    private static int ScoreAeo(string html, string text, string[] words)
    {
        var score = 0;
        var questionCount = QuestionRegex.Matches(text).Count;

        score += questionCount switch { 0 => 0, 1 => 10, 2 => 18, _ => 25 };
        if (ListRegex.IsMatch(html))    score += 20;
        if (HeadingRegex.IsMatch(html)) score += 15;

        if (DefinitionPatterns.Any(p => text.Contains(p))) score += 15;
        if (HowToPatterns.Any(p => text.Contains(p)))      score += 15;

        var sentences = SentenceRegex.Split(text).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        var shortRatio = sentences.Length > 0
            ? (double)sentences.Count(s => s.Split(' ').Length <= 18) / sentences.Length
            : 0;
        if (shortRatio >= 0.4) score += 10;

        return Math.Clamp(score, 0, 100);
    }

    private static int ScoreConversion(string text)
    {
        var score = 0;

        if (CtaWords.Any(w => text.Contains(w)))              score += 25;
        score += UrgencyWords.Count(w => text.Contains(w)) switch  { 0 => 0, 1 => 10, _ => 20 };
        score += BenefitWords.Count(w => text.Contains(w)) switch  { 0 => 0, 1 => 10, 2 => 15, _ => 20 };
        if (SocialProofWords.Any(w => text.Contains(w)))      score += 20;
        if (text.Contains(" you ") || text.Contains(" your ")) score += 15;

        return Math.Clamp(score, 0, 100);
    }

    private static int ScoreBrand(string text, AeoContentRefresherSettings settings)
    {
        var score = 0;

        var alwaysSay = SplitSetting(settings?.AlwaysSayPhrases);
        if (alwaysSay.Count == 0)
        {
            score += 34;
        }
        else
        {
            var found = alwaysSay.Count(p => text.Contains(p.ToLowerInvariant()));
            score += (int)((double)found / alwaysSay.Count * 34);
        }

        var forbidden = SplitSetting(settings?.ForbiddenWords);
        if (forbidden.Count == 0)
        {
            score += 33;
        }
        else
        {
            var violations = forbidden.Count(w => text.Contains(w.ToLowerInvariant()));
            score += violations == 0 ? 33 : Math.Max(0, 33 - violations * 11);
        }

        var neverSay = SplitSetting(settings?.NeverSayPhrases);
        if (neverSay.Count == 0)
        {
            score += 33;
        }
        else
        {
            var violations = neverSay.Count(p => text.Contains(p.ToLowerInvariant()));
            score += violations == 0 ? 33 : Math.Max(0, 33 - violations * 11);
        }

        return Math.Clamp(score, 0, 100);
    }

    // ─────────────────────── utilities ───────────────────────

    private static string StripHtml(string html) =>
        TagRegex.Replace(html ?? string.Empty, " ");

    private static int CountOccurrences(string text, string pattern)
    {
        var count = 0;
        var idx = 0;
        while ((idx = text.IndexOf(pattern, idx, StringComparison.Ordinal)) >= 0)
        {
            count++;
            idx += pattern.Length;
        }
        return count;
    }

    private static IList<string> SplitSetting(string value) =>
        string.IsNullOrWhiteSpace(value)
            ? new List<string>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Where(s => !string.IsNullOrEmpty(s))
                   .ToList();

    private static ContentInsightDto Insight(string category, string severity, string message, string tip) =>
        new() { Category = category, Severity = severity, Message = message, Tip = tip };
}
