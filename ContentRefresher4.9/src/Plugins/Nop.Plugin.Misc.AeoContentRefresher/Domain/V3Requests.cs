namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

// ▲ v3 ADDITION — request DTOs for new controller endpoints

public class ScanRequest
{
    public List<string> SelectedContentTypes { get; set; } = new();
    public string BlogTag { get; set; }
    public int? OlderThanDays { get; set; }
    public int? MaxAgeDays { get; set; }
    public string Mode { get; set; }
    public string ScanMode { get; set; } = "age+quality";  // "age" | "quality" | "age+quality"
    public int? MinQualityScore { get; set; }               // Only flag content below this score
}

public class UpdateFlagRequest
{
    public int FlagId { get; set; }
    public string Decision { get; set; }
    public string SuggestionOverride { get; set; }
}

public class SelectVariantRequest
{
    public int FlagId { get; set; }
    public int VariantId { get; set; }
}

public class PreviewPromptRequest
{
    public string ContentType { get; set; } = "BlogPost";
}

public class SnoozeRequest
{
    public string ContentType { get; set; }
    public int EntityId { get; set; }
    public int Days { get; set; } = 30;
}

public class RegenerateFlagRequest
{
    public int FlagId { get; set; }
    public string Tone { get; set; }
    public string Style { get; set; }
    public string TweakInstruction { get; set; }
}

public class GetVariantsRequest
{
    public int FlagId { get; set; }
    public int Count { get; set; } = 3;
    public string Tone { get; set; }
    public string Style { get; set; }
}

public class KeepWithNoteRequest
{
    public int FlagId { get; set; }
    public string Note { get; set; }
}

public class UndoDecisionRequest
{
    public int FlagId { get; set; }
    public string PreviousDecision { get; set; }
}

public class PublishWithNotesRequest
{
    public int RunId { get; set; }
    public string RunNotes { get; set; }
    public bool? AddUpdatedNote { get; set; }
    public bool? UpdateContentDate { get; set; }
}

public class DashboardPresetDto
{
    public string Name { get; set; }
    public string FiltersJson { get; set; }
    public DateTime SavedOnUtc { get; set; }
}

public class DashboardPresetRequest
{
    public string Name { get; set; }
    public string FiltersJson { get; set; }
}

public class RevertRunRequest
{
    public int RunId { get; set; }
}
