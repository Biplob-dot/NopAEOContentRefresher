using System.Text.Json;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public interface ICandidateReviewService
{
    Task MarkReviewedAsync(string contentType, int entityId);

    Task<bool> IsNeverReviewedAsync(string contentType, int entityId);
}

public class CandidateReviewService : ICandidateReviewService
{
    private readonly ISettingService _settingService;
    private readonly AeoContentRefresherSettings _settings;

    public CandidateReviewService(ISettingService settingService, AeoContentRefresherSettings settings)
    {
        _settingService = settingService;
        _settings = settings;
    }

    public async Task MarkReviewedAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        map[Key(contentType, entityId)] = DateTime.UtcNow.ToString("O");
        await SaveMapAsync(map);
    }

    public Task<bool> IsNeverReviewedAsync(string contentType, int entityId)
    {
        var map = LoadMap();
        return Task.FromResult(!map.ContainsKey(Key(contentType, entityId)));
    }

    private Dictionary<string, string> LoadMap()
    {
        if (string.IsNullOrWhiteSpace(_settings.ReviewedEntitiesJson))
            return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(_settings.ReviewedEntitiesJson)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    private async Task SaveMapAsync(Dictionary<string, string> map)
    {
        _settings.ReviewedEntitiesJson = JsonSerializer.Serialize(map);
        await _settingService.SaveSettingAsync(_settings);
    }

    private static string Key(string contentType, int entityId) => $"{contentType}|{entityId}";
}
