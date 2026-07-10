using Nop.Core;

namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class RefreshRun : BaseEntity
{
    public string ContentType { get; set; }
    public int EntityId { get; set; }
    public int LanguageId { get; set; }
    public string ContentField { get; set; }
    public int? CustomerId { get; set; }
    public string Mode { get; set; }
    public string Status { get; set; }
    public string Provider { get; set; }
    public string Model { get; set; }
    public string OriginalBody { get; set; }
    public string FinalBody { get; set; }
    public string DiffHtml { get; set; }
    public int FlagsCount { get; set; }
    public int AcceptedCount { get; set; }
    public int RejectedCount { get; set; }
    public string Notes { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? CompletedOnUtc { get; set; }

    // ▲ v3 ADDITION
    public string Tone { get; set; }
    public string StylePreset { get; set; }
    public string ReadingLevel { get; set; }
    public string RunNotes { get; set; }
    public int DurationMs { get; set; }
    public decimal EstimatedCostUsd { get; set; }
    public string TriggerType { get; set; } = "Manual";
}
