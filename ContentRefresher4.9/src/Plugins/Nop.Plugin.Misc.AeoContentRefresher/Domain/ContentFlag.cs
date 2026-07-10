namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class ContentFlag
{
    public string Id { get; set; }
    public string Category { get; set; }
    public string CategoryLabel { get; set; }
    public string Phrase { get; set; }
    public string Sentence { get; set; }
    public int Offset { get; set; }
    public string Reason { get; set; }
}
