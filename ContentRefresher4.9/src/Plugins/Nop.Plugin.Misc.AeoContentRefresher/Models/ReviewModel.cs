using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record ReviewModel : BaseNopModel
{
    // ── Flag-review core (backward-compat) ──
    public int RunId { get; set; } = 0;
    public string DiffHtml { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int FlagsCount { get; set; } = 0;
    public int AcceptedCount { get; set; } = 0;
    public int RejectedCount { get; set; } = 0;

    // ── Studio additions ──
    public string OriginalBody { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string ContentTitle { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Tone { get; set; } = string.Empty;
    public string StylePreset { get; set; } = string.Empty;
    public string ReadingLevel { get; set; } = string.Empty;
    public string AdminEditUrl { get; set; } = string.Empty;
    public ContentScoreDto OriginalScore { get; set; } = new();

    public IList<SelectListItem> AvailableTones { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableStyles { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableReadingLevels { get; set; } = new List<SelectListItem>();
}
