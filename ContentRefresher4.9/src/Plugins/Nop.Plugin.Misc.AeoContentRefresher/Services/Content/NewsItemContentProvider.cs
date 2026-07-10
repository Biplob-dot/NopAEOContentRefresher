using Nop.Core.Domain.News;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Services.News;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public class NewsItemContentProvider : IContentProvider
{
    private readonly INewsService _newsService;

    public NewsItemContentProvider(INewsService newsService)
    {
        _newsService = newsService;
    }

    public ContentType ContentType => ContentType.NewsItem;

    public async Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        if (!settings.EnableNewsItems)
            return new List<ContentCandidateDto>();

        var excluded = ContentProviderHelper.ParseExcludedIds(settings.ExcludedEntityIds);
        var limit = Math.Min(Math.Max(query.Limit, 1), 200);
        var items = await _newsService.GetAllNewsAsync(query.LanguageId, query.StoreId, 0, int.MaxValue, false);
        var results = new List<ContentCandidateDto>();

        foreach (var item in items)
        {
            if (excluded.Contains(item.Id))
                continue;

            var lastDate = item.StartDateUtc ?? item.CreatedOnUtc;
            if (!ContentProviderHelper.IsOlderThan(lastDate, query, settings))
                continue;

            if (string.IsNullOrWhiteSpace(item.Full))
                continue;

            results.Add(new ContentCandidateDto
            {
                EntityId = item.Id,
                ContentType = nameof(ContentType.NewsItem),
                Title = item.Title,
                LanguageId = item.LanguageId,
                ContentField = "Full",
                LastDate = lastDate,
                AdminEditUrl = string.Format(AeoContentRefresherDefaults.NewsEditUrl, item.Id)
            });

            if (results.Count >= limit)
                break;
        }

        return results;
    }

    public async Task<ContentSnapshot> GetSnapshotAsync(ContentCandidateDto candidate)
    {
        var item = await _newsService.GetNewsByIdAsync(candidate.EntityId)
                   ?? throw new InvalidOperationException($"News item {candidate.EntityId} not found.");

        return new ContentSnapshot
        {
            Title = item.Title,
            Body = item.Full ?? string.Empty,
            ContentField = "Full",
            LastRelevantDate = item.StartDateUtc ?? item.CreatedOnUtc
        };
    }

    public async Task PublishAsync(ContentCandidateDto candidate, string finalBody, PublishOptions options)
    {
        var item = await _newsService.GetNewsByIdAsync(candidate.EntityId)
                   ?? throw new InvalidOperationException($"News item {candidate.EntityId} not found.");

        item.Full = finalBody;
        if (options.UpdateContentDate)
            item.StartDateUtc = DateTime.UtcNow;

        await _newsService.UpdateNewsAsync(item);
    }
}
