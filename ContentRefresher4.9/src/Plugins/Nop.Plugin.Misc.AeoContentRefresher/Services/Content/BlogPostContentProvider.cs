using Nop.Core.Domain.Blogs;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Services.Blogs;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public class BlogPostContentProvider : IContentProvider
{
    private readonly IBlogService _blogService;

    public BlogPostContentProvider(IBlogService blogService)
    {
        _blogService = blogService;
    }

    public ContentType ContentType => ContentType.BlogPost;

    public async Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        if (!settings.EnableBlogPosts)
            return new List<ContentCandidateDto>();

        var excluded = ContentProviderHelper.ParseExcludedIds(settings.ExcludedEntityIds);
        var limit = Math.Min(Math.Max(query.Limit, 1), 200);
        var languageId = query.LanguageId;

        var posts = !string.IsNullOrWhiteSpace(query.BlogTag)
            ? await _blogService.GetAllBlogPostsByTagAsync(query.StoreId, languageId, query.BlogTag.Trim(), 0, int.MaxValue, false)
            : await _blogService.GetAllBlogPostsAsync(query.StoreId, languageId, pageIndex: 0, pageSize: int.MaxValue, showHidden: false);

        var results = new List<ContentCandidateDto>();
        foreach (var post in posts)
        {
            if (excluded.Contains(post.Id))
                continue;

            var lastDate = post.StartDateUtc ?? post.CreatedOnUtc;
            if (!ContentProviderHelper.IsOlderThan(lastDate, query, settings))
                continue;

            if (string.IsNullOrWhiteSpace(post.Body))
                continue;

            results.Add(new ContentCandidateDto
            {
                EntityId = post.Id,
                ContentType = nameof(ContentType.BlogPost),
                Title = post.Title,
                LanguageId = post.LanguageId,
                ContentField = "Body",
                LastDate = lastDate,
                AdminEditUrl = string.Format(AeoContentRefresherDefaults.BlogEditUrl, post.Id)
            });

            if (results.Count >= limit)
                break;
        }

        return results;
    }

    public async Task<ContentSnapshot> GetSnapshotAsync(ContentCandidateDto candidate)
    {
        var post = await _blogService.GetBlogPostByIdAsync(candidate.EntityId)
                   ?? throw new InvalidOperationException($"Blog post {candidate.EntityId} not found.");

        return new ContentSnapshot
        {
            Title = post.Title,
            Body = post.Body ?? string.Empty,
            ContentField = "Body",
            LastRelevantDate = post.StartDateUtc ?? post.CreatedOnUtc
        };
    }

    public async Task PublishAsync(ContentCandidateDto candidate, string finalBody, PublishOptions options)
    {
        var post = await _blogService.GetBlogPostByIdAsync(candidate.EntityId)
                   ?? throw new InvalidOperationException($"Blog post {candidate.EntityId} not found.");

        post.Body = finalBody;
        if (options.UpdateContentDate)
            post.StartDateUtc = DateTime.UtcNow;

        await _blogService.UpdateBlogPostAsync(post);
    }
}
