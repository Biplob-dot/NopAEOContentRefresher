namespace Nop.Plugin.Misc.AeoContentRefresher.Domain.Studio;

public class ContentScoreDto
{
    public int Seo { get; set; }
    public int Readability { get; set; }
    public int Aeo { get; set; }
    public int Conversion { get; set; }
    public int Brand { get; set; }
    public int Overall => (Seo + Readability + Aeo + Conversion + Brand) / 5;
}

public class StudioVariantDto
{
    public string VariantType { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public ContentScoreDto Score { get; set; } = new();
    public IList<string> KeyChanges { get; set; } = new List<string>();
}

public class ContentInsightDto
{
    public string Category { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Tip { get; set; } = string.Empty;
}

public class GenerateStudioVariantsRequest
{
    public int RunId { get; set; }
    public string Tone { get; set; } = string.Empty;
    public string Style { get; set; } = string.Empty;
    public string ReadingLevel { get; set; } = string.Empty;
    public IList<string> VariantTypes { get; set; } = new List<string>();
}

public class ApplyStudioVariantRequest
{
    public int RunId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool AddUpdatedNote { get; set; }
    public bool BumpDate { get; set; }
    public string RunNotes { get; set; } = string.Empty;
}

public class StudioQuickEditRequest
{
    public string Text { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Tone { get; set; } = string.Empty;
    public int? RunId { get; set; }
}

public class ScoreContentRequest
{
    public string Html { get; set; } = string.Empty;
}
