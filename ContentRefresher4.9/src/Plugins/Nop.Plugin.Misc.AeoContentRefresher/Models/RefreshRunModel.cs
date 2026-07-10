using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record RefreshRunModel : BaseNopEntityModel
{
    public string ContentType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public int FlagsCount { get; set; }
    public int AcceptedCount { get; set; }
    public string CreatedOn { get; set; } = string.Empty;
    public string CompletedOn { get; set; } = string.Empty;
    public string TriggeredBy { get; set; } = string.Empty;
    // ▲ v3
    public string Tone { get; set; } = string.Empty;
    public decimal EstimatedCostUsd { get; set; }
    public int DurationMs { get; set; }
    public string RunNotes { get; set; } = string.Empty;
}
