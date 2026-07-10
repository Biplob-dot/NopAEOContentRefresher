using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public interface IScanSignalService
{
    IReadOnlyList<ScanSignalDefinition> GetDefinitions();

    IList<ScanSignalStateDto> GetStates(AeoContentRefresherSettings settings);

    Task SaveStatesAsync(AeoContentRefresherSettings settings, IList<ScanSignalStateDto> states, int storeScope);

    Task<IList<FlagChipDto>> EvaluateAsync(
        ContentCandidateDto candidate,
        ContentSnapshot snapshot,
        AeoContentRefresherSettings settings);
}
