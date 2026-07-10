using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;

/// <summary>▲ v3 ADDITION — builds system + user prompts from layered tone/style/brand-voice inputs.</summary>
public interface IPromptComposerService
{
    (string SystemPrompt, string UserPrompt) Compose(PromptComposerRequest request);
}

public class PromptComposerRequest
{
    public string ContentType { get; set; }
    public string Title { get; set; }
    public DateTime OriginalDate { get; set; }
    public IList<ContentFlag> Flags { get; set; }
    public string TonePreset { get; set; }
    public string StylePreset { get; set; }
    public string ReadingLevel { get; set; }
    public string TweakInstruction { get; set; }
    public string KeywordWatchlist { get; set; }
    // Product context
    public decimal? ProductPrice { get; set; }
    public int? StockQuantity { get; set; }
    public string ManufacturerName { get; set; }
}
