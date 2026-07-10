using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;

public interface IContentStudioService
{
    Task<IList<StudioVariantDto>> GenerateVariantsAsync(
        RefreshRun run,
        AeoContentRefresherSettings settings,
        IList<string> variantTypes,
        string tone,
        string style,
        string readingLevel,
        CancellationToken ct = default);

    Task<string> QuickEditAsync(
        string text,
        string action,
        string tone,
        AeoContentRefresherSettings settings,
        int? runId = null,
        CancellationToken ct = default);
}
