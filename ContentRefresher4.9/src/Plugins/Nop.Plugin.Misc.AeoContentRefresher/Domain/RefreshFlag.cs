using Nop.Core;

namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class RefreshFlag : BaseEntity
{
    public int RunId { get; set; }
    public string FlagKey { get; set; }
    public string Category { get; set; }
    public string CategoryLabel { get; set; }
    public string Phrase { get; set; }
    public string Sentence { get; set; }
    public string Reason { get; set; }
    public string Suggestion { get; set; }
    public string Rationale { get; set; }
    public string Verdict { get; set; }
    public string Decision { get; set; }
    public int? DecidedByCustomerId { get; set; }
    public DateTime? DecidedOnUtc { get; set; }

    // ▲ v3 ADDITION
    public int QualityScore { get; set; }
    public string TweakInstruction { get; set; }
    public string EditedSuggestion { get; set; }
    public string KeptWithNote { get; set; }
}
