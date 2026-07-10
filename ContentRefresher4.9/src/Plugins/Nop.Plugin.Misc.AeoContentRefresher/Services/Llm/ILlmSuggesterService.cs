using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

public interface ILlmSuggesterService
{
    Task<IList<FlagSuggestion>> SuggestAsync(
        IList<ContentFlag> flags,
        string title,
        DateTime originalDate,
        AeoContentRefresherSettings settings,
        int? runId = null,
        CancellationToken cancellationToken = default);

    Task<IList<FlagSuggestion>> SuggestAsync(
        IList<ContentFlag> flags,
        string title,
        DateTime originalDate,
        AeoContentRefresherSettings settings,
        int? runId,
        string contentType,
        string tone,
        string style,
        string tweakInstruction,
        CancellationToken cancellationToken = default);
}
