using System.Text.Json;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

/// <summary>▲ v3 ADDITION — persists snooze state in AeoContentRefresherSettings.SnoozedEntitiesJson.</summary>
public class SnoozeService : ISnoozeService
{
    private readonly ISettingService _settingService;
    private readonly AeoContentRefresherSettings _settings;

    public SnoozeService(ISettingService settingService, AeoContentRefresherSettings settings)
    {
        _settingService = settingService;
        _settings       = settings;
    }

    public async Task SnoozeAsync(string contentType, int entityId, int days)
    {
        var map = LoadMap();
        map[Key(contentType, entityId)] = DateTime.UtcNow.AddDays(days).ToString("O");
        await SaveMapAsync(map);
    }

    public async Task UnsnoozeAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        map.Remove(Key(contentType, entityId));
        await SaveMapAsync(map);
    }

    public Task<bool> IsSnoozedAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        if (!map.TryGetValue(Key(contentType, entityId), out var iso))
            return Task.FromResult(false);

        var until = DateTime.Parse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind);
        return Task.FromResult(until > DateTime.UtcNow);
    }

    private Dictionary<string, string> LoadMap()
    {
        var json = _settings.SnoozedEntitiesJson;
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    private async Task SaveMapAsync(Dictionary<string, string> map)
    {
        _settings.SnoozedEntitiesJson = JsonSerializer.Serialize(map);
        await _settingService.SaveSettingAsync(_settings);
    }

    private static string Key(string contentType, int entityId) => $"{contentType}|{entityId}";
}
