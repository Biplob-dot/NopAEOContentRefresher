namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class ContentSnapshot
{
    public string Title { get; set; }
    public string Body { get; set; }
    public DateTime LastRelevantDate { get; set; }
    public string ContentField { get; set; }
}
