namespace Nop.Plugin.Misc.AeoContentRefresher.Domain;

public class ScanCacheEntry
{
    public DateTime ScannedAtUtc { get; set; }
    public List<ContentCandidateDto> Results { get; set; } = new();
}
