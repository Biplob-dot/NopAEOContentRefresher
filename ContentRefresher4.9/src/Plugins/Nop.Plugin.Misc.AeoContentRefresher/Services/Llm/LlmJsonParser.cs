using System.Text.Json;
using System.Text.RegularExpressions;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public static class LlmJsonParser
{
    public static IList<FlagSuggestion> Parse(string raw, IList<ContentFlag> flags)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return KeepAll(flags);

        var json = StripFences(raw.Trim());

        try
        {
            if (json.StartsWith('{'))
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("flags", out var arr))
                    return ParseArray(arr.GetRawText(), flags);
            }

            if (json.StartsWith('['))
                return ParseArray(json, flags);

            return KeepAll(flags);
        }
        catch
        {
            return KeepAll(flags);
        }
    }

    private static IList<FlagSuggestion> ParseArray(string json, IList<ContentFlag> flags)
    {
        List<FlagSuggestion> list;
        try
        {
            list = JsonSerializer.Deserialize<List<FlagSuggestion>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<FlagSuggestion>();
        }
        catch
        {
            var partial = ExtractPartialArray(json);
            list = JsonSerializer.Deserialize<List<FlagSuggestion>>(partial,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<FlagSuggestion>();
        }

        var byId = list.Where(s => !string.IsNullOrEmpty(s.Id))
            .GroupBy(s => s.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var result = new List<FlagSuggestion>();
        foreach (var flag in flags)
        {
            if (byId.TryGetValue(flag.Id, out var suggestion))
            {
                suggestion.Suggestion = StripHtml(suggestion.Suggestion);
                result.Add(suggestion);
            }
            else
            {
                result.Add(new FlagSuggestion { Id = flag.Id, Verdict = "keep", Suggestion = string.Empty, Rationale = "No LLM response for flag." });
            }
        }

        return result;
    }

    private static string ExtractPartialArray(string json)
    {
        var last = json.LastIndexOf('}');
        if (last < 0)
            return "[]";

        return json[..(last + 1)] + "]";
    }

    private static string StripFences(string raw)
    {
        var m = Regex.Match(raw, @"```(?:json)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : raw;
    }

    private static IList<FlagSuggestion> KeepAll(IList<ContentFlag> flags) =>
        flags.Select(f => new FlagSuggestion { Id = f.Id, Verdict = "keep", Suggestion = string.Empty, Rationale = string.Empty }).ToList();

    public static string StripHtml(string input) =>
        string.IsNullOrEmpty(input) ? string.Empty : Regex.Replace(input, "<[^>]*>", string.Empty);
}
