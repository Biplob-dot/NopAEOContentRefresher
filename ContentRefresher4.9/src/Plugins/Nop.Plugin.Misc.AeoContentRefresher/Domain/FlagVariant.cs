using Nop.Core;

namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

/// <summary>▲ v3 ADDITION — stores LLM-generated alternative suggestions for a flag.</summary>
public class FlagVariant : BaseEntity
{
    public int FlagId { get; set; }
    public int VariantIndex { get; set; }
    public string Suggestion { get; set; }
    public string Rationale { get; set; }
    public bool IsSelected { get; set; }
}
