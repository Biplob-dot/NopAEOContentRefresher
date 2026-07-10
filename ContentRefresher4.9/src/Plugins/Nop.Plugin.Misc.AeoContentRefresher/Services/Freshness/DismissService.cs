using System.Text.Json;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public interface IDismissService
{
    Task DismissAsync(string contentType, int entityId, string reason = null);

    Task UndismissAsync(string contentType, int entityId);

    Task<bool> IsDismissedAsync(string contentType, int entityId);
}

public class DismissService : IDismissService
{
    private readonly ISettingService _settingService;
    private readonly AeoContentRefresherSettings _settings;

    public DismissService(ISettingService settingService, AeoContentRefresherSettings settings)
    {
        _settingService = settingService;
        _settings = settings;
    }

    public async Task DismissAsync(string contentType, int entityId, string reason = null)
    {
        var map = LoadMap();
        map[Key(contentType, entityId)] = reason ?? DateTime.UtcNow.ToString("O");
        await SaveMapAsync(map);
    }

    public async Task UndismissAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        map.Remove(Key(contentType, entityId));
        await SaveMapAsync(map);
    }

    public Task<bool> IsDismissedAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        return Task.FromResult(map.ContainsKey(Key(contentType, entityId)));
    }

    private Dictionary<string, string> LoadMap()
    {
        if (string.IsNullOrWhiteSpace(_settings.DismissedEntitiesJson))
            return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(_settings.DismissedEntitiesJson)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    private async Task SaveMapAsync(Dictionary<string, string> map)
    {
        _settings.DismissedEntitiesJson = JsonSerializer.Serialize(map);
        await _settingService.SaveSettingAsync(_settings);
    }

    private static string Key(string contentType, int entityId) => $"{contentType}|{entityId}";
}
