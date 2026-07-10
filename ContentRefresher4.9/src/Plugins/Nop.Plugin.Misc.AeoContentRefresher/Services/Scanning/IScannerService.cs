using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;

public interface IScannerService
{
    IList<ContentFlag> Scan(string html, DateTime originalDate, AeoContentRefresherSettings settings);
}
