namespace Nop.Plugin.Misc.AeoContentRefresher;

public static class AeoContentRefresherDefaults
{
    public const string SystemName = "Misc.AeoContentRefresher";

    public const string BlogEditUrl = "/Admin/Blog/BlogPostEdit/{0}";
    public const string NewsEditUrl = "/Admin/News/NewsItemEdit/{0}";
    public const string TopicEditUrl = "/Admin/Topic/Edit/{0}";
    public const string ProductEditUrl = "/Admin/Product/Edit/{0}";

    public const string LlmHttpClientName = "AeoCr.LlmClient";

    public const string ScheduleTaskType =
        "Nop.Plugin.Misc.AeoContentRefresher.ScheduleTasks.AutoRefreshScheduleTask, Nop.Plugin.Misc.AeoContentRefresher";

    public const string ScheduleTaskName = "AEO Content Refresher — Auto Refresh";

    public const string DefaultEnabledCategoriesJson =
        """{"PastYear":true,"ExplicitDate":true,"RelativeTime":true,"Future":true,"Novelty":true,"QuarterSeason":true,"Events":true,"StatPhrases":true}""";

    public static class CacheKeys
    {
        public const string ScanResult = "ScanResult";
        public const string DashboardPresets = "AeoCr.DashboardPresets";
    }

    public static class Permissions
    {
        public const string Manage = "Misc.AeoContentRefresher.Manage";
        public const string Publish = "Misc.AeoContentRefresher.Publish";
        public const string Configure = "Misc.AeoContentRefresher.Configure";
    }

    /// <summary>Must match <see cref="Infrastructure.AdminMenuEventConsumer"/> and <c>SetActiveMenuItemSystemName</c> in views.</summary>
    public static class AdminMenuSystemNames
    {
        public const string Root = SystemName;
        public const string Dashboard = $"{SystemName}.Dashboard";
        public const string Review = $"{SystemName}.Review";
        public const string Log = $"{SystemName}.Log";
        public const string Analytics = $"{SystemName}.Analytics";
    }

    // ▲ v3 ADDITION — Tone preset instructions
    public static class ToneInstructions
    {
        public static readonly IReadOnlyDictionary<string, string> All =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Professional"]   = "Use professional, business-appropriate language. Avoid contractions and slang.",
                ["Conversational"] = "Use a friendly, conversational tone. Contractions are fine.",
                ["Playful"]        = "Be light-hearted and playful. Short sentences, occasional humour.",
                ["Authoritative"]  = "Project confidence and expertise. Active voice, declarative sentences.",
                ["Friendly"]       = "Warm and approachable. Use 'you' and 'we'.",
                ["Technical"]      = "Precise and technical. Use domain-specific terms accurately.",
                ["Luxury"]         = "Elevated, aspirational language. Avoid discounting language.",
                ["Urgent"]         = "Create urgency without being pushy. Action-oriented verbs.",
                ["Editorial"]      = "Journalistic style. Impartial, factual, third-person."
            };

        public static string Get(string key) =>
            All.TryGetValue(key ?? "Professional", out var v) ? v : All["Professional"];
    }

    // ▲ v3 ADDITION — Style preset instructions
    public static class StyleInstructions
    {
        public static readonly IReadOnlyDictionary<string, string> All =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Concise"]      = "Be concise. Prefer shorter sentences and tighter phrasing.",
                ["Detailed"]     = "Be thorough and descriptive. Don't omit relevant context.",
                ["Storytelling"] = "Use narrative structure where natural.",
                ["BulletDriven"] = "Prefer bullet-point lists over paragraphs where content allows.",
                ["QuestionLed"]  = "Lead with a rhetorical question to engage the reader."
            };

        public static string Get(string key) =>
            All.TryGetValue(key ?? "Concise", out var v) ? v : All["Concise"];
    }

    // ▲ v3 ADDITION — Reading level instructions
    public static class ReadingLevelInstructions
    {
        public static readonly IReadOnlyDictionary<string, string> All =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Elementary"]   = "Write at an elementary reading level (Flesch ~90-100). Short words and sentences.",
                ["MiddleSchool"] = "Write at a middle-school reading level (Flesch ~70-90).",
                ["HighSchool"]   = "Write at a high-school reading level (Flesch ~50-70).",
                ["College"]      = "Write at a college reading level (Flesch ~30-50).",
                ["Expert"]       = "Write for expert readers (Flesch ~0-30). Technical precision over readability."
            };

        public static string Get(string key) =>
            All.TryGetValue(key ?? "HighSchool", out var v) ? v : All["HighSchool"];
    }

    // ▲ v3 ADDITION — default prompt templates
    public const string DefaultBasePromptTemplate = """
Content title: {title}
Originally published: {originalDate} ({months} months ago)
Today's date: {today}

{toneInstruction}

Flagged phrases to review:
{flags}
""";

    public const string DefaultProductPromptTemplate = """
Product: {title}
Current price: {price}
In stock: {inStock}
Manufacturer: {manufacturer}
Originally published: {originalDate} ({months} months ago)
Today's date: {today}

{toneInstruction}

Flagged phrases to review:
{flags}
""";
}
