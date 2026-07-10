using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;

public interface IInlineDiffService
{
    string BuildInlineDiffHtml(string sourceHtml, IList<(ContentFlag Flag, string Suggestion)> flagsWithSuggestions);
    string ApplyReplacements(string html, IList<(string Phrase, string Replacement)> accepted);
    string InjectUpdatedNote(string html, DateTime originalDate, DateTime updatedDate);
    string RemoveUpdatedNote(string html);
}
