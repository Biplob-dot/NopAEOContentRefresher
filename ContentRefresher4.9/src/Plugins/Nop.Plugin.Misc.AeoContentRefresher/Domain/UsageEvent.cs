using Nop.Core;

namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

/// <summary>▲ v3 ADDITION — records one LLM API call for cost tracking.</summary>
public class UsageEvent : BaseEntity
{
    public int RunId { get; set; }
    public string Provider { get; set; }
    public string Model { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public decimal EstimatedCostUsd { get; set; }
    public DateTime OccurredOnUtc { get; set; }
}
