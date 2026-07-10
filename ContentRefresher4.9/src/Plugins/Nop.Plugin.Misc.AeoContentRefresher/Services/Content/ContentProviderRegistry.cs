using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public class ContentProviderRegistry
{
    private readonly IEnumerable<IContentProvider> _providers;

    public ContentProviderRegistry(IEnumerable<IContentProvider> providers)
    {
        _providers = providers;
    }

    public IContentProvider Get(ContentType contentType) =>
        _providers.FirstOrDefault(p => p.ContentType == contentType)
        ?? throw new InvalidOperationException($"No content provider for {contentType}");

    public IContentProvider Get(string contentTypeName)
    {
        if (string.IsNullOrWhiteSpace(contentTypeName))
            throw new ArgumentException("Content type is required.", nameof(contentTypeName));

        if (!Enum.TryParse<ContentType>(contentTypeName, ignoreCase: true, out var contentType))
            throw new ArgumentException($"Unknown content type '{contentTypeName}'.", nameof(contentTypeName));

        return Get(contentType);
    }

    public IEnumerable<IContentProvider> GetAll() => _providers;
}
