using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION — variant generation and selection for individual flags.</summary>
public interface IVariantService
{
    Task<IList<FlagVariant>> GenerateVariantsAsync(
        int flagId,
        int count,
        string tone,
        string style,
        AeoContentRefresherSettings settings,
        CancellationToken ct = default);

    Task SelectVariantAsync(int variantId);
    Task<IList<FlagVariant>> GetVariantsAsync(int flagId);
}
