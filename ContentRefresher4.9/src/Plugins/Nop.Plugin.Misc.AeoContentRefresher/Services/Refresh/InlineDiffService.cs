using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;

public class InlineDiffService : IInlineDiffService
{
    private static readonly Regex UpdatedNoteRegex = new(
        @"<p\s+class=""aeocr-updated-note""[^>]*>[\s\S]*?</p>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public string BuildInlineDiffHtml(string sourceHtml, IList<(ContentFlag Flag, string Suggestion)> flagsWithSuggestions)
    {
        if (string.IsNullOrEmpty(sourceHtml) || flagsWithSuggestions == null || flagsWithSuggestions.Count == 0)
            return sourceHtml ?? string.Empty;

        var ordered = flagsWithSuggestions
            .Where(f => !string.IsNullOrEmpty(f.Flag?.Phrase))
            .OrderByDescending(f => f.Flag.Phrase.Length)
            .ThenByDescending(f => f.Flag.Offset)
            .ToList();

        var html = sourceHtml;
        foreach (var (flag, suggestion) in ordered)
        {
            var mark = string.IsNullOrWhiteSpace(suggestion)
                ? RenderKeepFlagMark(flag)
                : RenderFlagMark(flag, suggestion);
            html = ReplaceFirstOutsideAttributes(html, flag.Phrase, mark);
        }

        return html;
    }

    public string ApplyReplacements(string html, IList<(string Phrase, string Replacement)> accepted)
    {
        var result = html ?? string.Empty;
        foreach (var (phrase, replacement) in accepted.OrderByDescending(a => a.Phrase?.Length ?? 0))
        {
            if (string.IsNullOrEmpty(phrase) || string.IsNullOrEmpty(replacement))
                continue;

            var prev = result;
            result = ReplaceFirstOutsideAttributes(result, phrase, replacement) ?? result;
            if (result == prev)
                result = ReplaceFirstCaseInsensitive(result, phrase, replacement);
        }

        return result;
    }

    public string InjectUpdatedNote(string html, DateTime originalDate, DateTime updatedDate)
    {
        html = RemoveUpdatedNote(html);
        var note = $"<p class=\"aeocr-updated-note\"><em>Originally published {originalDate:MMMM d, yyyy} · Updated {updatedDate:MMMM d, yyyy}</em></p>";
        return note + (html ?? string.Empty);
    }

    public string RemoveUpdatedNote(string html) =>
        string.IsNullOrEmpty(html) ? string.Empty : UpdatedNoteRegex.Replace(html, string.Empty);

    private static string RenderKeepFlagMark(ContentFlag flag)
    {
        var safeOriginal = HtmlEncoder.Default.Encode(flag.Phrase);
        var attrFlagId = HtmlEncoder.Default.Encode(flag.Id);
        var attrCategory = HtmlEncoder.Default.Encode(flag.Category);
        var attrRationale = HtmlEncoder.Default.Encode(flag.Reason ?? string.Empty);

        return $"""
<mark class="aeocr-edit aeocr-keep" data-flag-id="{attrFlagId}" data-original="{safeOriginal}" data-suggestion="" data-category="{attrCategory}" data-rationale="{attrRationale}" title="{attrCategory}: {attrRationale} (keep)">
  <span class="aeocr-del">{safeOriginal}</span>
  <span class="aeocr-controls">
    <button type="button" class="aeocr-accept">✓</button>
    <button type="button" class="aeocr-reject">✗</button>
  </span>
</mark>
""";
    }

    private static string RenderFlagMark(ContentFlag flag, string suggestion)
    {
        var safeOriginal = HtmlEncoder.Default.Encode(flag.Phrase);
        var safeSuggestion = HtmlEncoder.Default.Encode(LlmJsonParser.StripHtml(suggestion));
        var attrOriginal = HtmlEncoder.Default.Encode(flag.Phrase);
        var attrSuggestion = HtmlEncoder.Default.Encode(suggestion);
        var attrFlagId = HtmlEncoder.Default.Encode(flag.Id);
        var attrCategory = HtmlEncoder.Default.Encode(flag.Category);
        var attrRationale = HtmlEncoder.Default.Encode(flag.Reason ?? string.Empty);

        return $"""
<mark class="aeocr-edit" data-flag-id="{attrFlagId}" data-original="{attrOriginal}" data-suggestion="{attrSuggestion}" data-category="{attrCategory}" data-rationale="{attrRationale}" title="{attrCategory}: {attrRationale}">
  <span class="aeocr-del">{safeOriginal}</span>
  <span class="aeocr-ins">{safeSuggestion}</span>
  <span class="aeocr-controls">
    <button type="button" class="aeocr-accept">✓</button>
    <button type="button" class="aeocr-reject">✗</button>
  </span>
</mark>
""";
    }

    private static string ReplaceFirstOutsideAttributes(string html, string phrase, string replacement)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrEmpty(phrase))
            return html;

        var idx = 0;
        while ((idx = html.IndexOf(phrase, idx, StringComparison.Ordinal)) >= 0)
        {
            if (!HtmlToTextMapper.IsInsideHtmlAttribute(html, idx))
                return html[..idx] + replacement + html[(idx + phrase.Length)..];

            idx += phrase.Length;
        }

        return html;
    }

    private static string ReplaceFirstCaseInsensitive(string html, string phrase, string replacement)
    {
        var idx = html.IndexOf(phrase, StringComparison.OrdinalIgnoreCase);
        return idx < 0 ? html : html[..idx] + replacement + html[(idx + phrase.Length)..];
    }
}
