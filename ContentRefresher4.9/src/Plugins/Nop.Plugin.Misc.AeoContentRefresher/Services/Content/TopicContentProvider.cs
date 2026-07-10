using Nop.Core;
using Nop.Core.Domain.Topics;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Services.Localization;
using Nop.Services.Topics;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public class TopicContentProvider : IContentProvider
{
    private readonly ITopicService _topicService;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly ILanguageService _languageService;
    private readonly IWorkContext _workContext;

    public TopicContentProvider(ITopicService topicService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ILanguageService languageService,
        IWorkContext workContext)
    {
        _topicService = topicService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _languageService = languageService;
        _workContext = workContext;
    }

    public ContentType ContentType => ContentType.Topic;

    public async Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        if (!settings.EnableTopics)
            return new List<ContentCandidateDto>();

        var excluded = ContentProviderHelper.ParseExcludedIds(settings.ExcludedEntityIds);
        var limit = Math.Min(Math.Max(query.Limit, 1), 200);
        var topics = await _topicService.GetAllTopicsAsync(query.StoreId, showHidden: false);
        var workingLanguage = await _workContext.GetWorkingLanguageAsync();
        var primaryLanguageId = query.LanguageId > 0 ? query.LanguageId : workingLanguage.Id;

        var languages = settings.ScanAllLanguages
            ? await _languageService.GetAllLanguagesAsync(showHidden: true)
            : new List<Nop.Core.Domain.Localization.Language>
            {
                await _languageService.GetLanguageByIdAsync(primaryLanguageId)
                    ?? workingLanguage
            };

        var results = new List<ContentCandidateDto>();
        foreach (var topic in topics)
        {
            if (excluded.Contains(topic.Id))
                continue;

            foreach (var language in languages.Where(l => l != null))
            {
                var body = await _localizationService.GetLocalizedAsync(topic, t => t.Body, language.Id);
                if (string.IsNullOrWhiteSpace(body))
                    continue;

                var effectiveDays = query.OlderThanDays ?? settings.OlderThanDays;
                var lastDate = topic.AvailableStartDateTimeUtc ?? DateTime.UtcNow.AddDays(-effectiveDays - 1);
                if (!ContentProviderHelper.IsOlderThan(lastDate, query, settings))
                    continue;

                var localizedTitle = await _localizationService.GetLocalizedAsync(topic, t => t.Title, language.Id);
                results.Add(new ContentCandidateDto
                {
                    EntityId = topic.Id,
                    ContentType = nameof(ContentType.Topic),
                    Title = ContentProviderHelper.ResolveDisplayTitle(localizedTitle, topic.Title, topic.SystemName),
                    LanguageId = language.Id,
                    ContentField = "Body",
                    LastDate = lastDate,
                    AdminEditUrl = string.Format(AeoContentRefresherDefaults.TopicEditUrl, topic.Id)
                });

                if (results.Count >= limit)
                    return results;
            }
        }

        return results;
    }

    public async Task<ContentSnapshot> GetSnapshotAsync(ContentCandidateDto candidate)
    {
        var topic = await _topicService.GetTopicByIdAsync(candidate.EntityId)
                    ?? throw new InvalidOperationException($"Topic {candidate.EntityId} not found.");
        var languageId = await ResolveLanguageIdAsync(candidate.LanguageId);

        var body = await _localizationService.GetLocalizedAsync(topic, t => t.Body, languageId);
        var localizedTitle = await _localizationService.GetLocalizedAsync(topic, t => t.Title, languageId);
        var title = ContentProviderHelper.ResolveDisplayTitle(localizedTitle, topic.Title, topic.SystemName);

        return new ContentSnapshot
        {
            Title = title,
            Body = body ?? string.Empty,
            ContentField = "Body",
            LastRelevantDate = topic.AvailableStartDateTimeUtc ?? DateTime.UtcNow
        };
    }

    public async Task PublishAsync(ContentCandidateDto candidate, string finalBody, PublishOptions options)
    {
        var topic = await _topicService.GetTopicByIdAsync(candidate.EntityId)
                    ?? throw new InvalidOperationException($"Topic {candidate.EntityId} not found.");
        var languageId = await ResolveLanguageIdAsync(candidate.LanguageId);

        await _localizedEntityService.SaveLocalizedValueAsync(topic, t => t.Body, finalBody, languageId);

        if (options.UpdateContentDate)
        {
            topic.AvailableStartDateTimeUtc = DateTime.UtcNow;
            await _topicService.UpdateTopicAsync(topic);
        }
    }

    private async Task<int> ResolveLanguageIdAsync(int languageId)
    {
        if (languageId > 0)
            return languageId;

        var workingLanguage = await _workContext.GetWorkingLanguageAsync();
        if (workingLanguage?.Id > 0)
            return workingLanguage.Id;

        var firstLanguage = (await _languageService.GetAllLanguagesAsync(showHidden: true)).FirstOrDefault();
        if (firstLanguage?.Id > 0)
            return firstLanguage.Id;

        throw new InvalidOperationException("Cannot publish localized topic content because no valid language is available.");
    }
}
