namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

/// <summary>▲ v3 ADDITION — snooze entities so they are skipped during candidate discovery.</summary>
public interface ISnoozeService
{
    Task SnoozeAsync(string contentType, int entityId, int days);
    Task UnsnoozeAsync(string contentType, int entityId);
    Task<bool> IsSnoozedAsync(string contentType, int entityId);
}
