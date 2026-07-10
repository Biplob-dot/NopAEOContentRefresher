using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Services.Catalog;
using Nop.Services.Localization;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Content;

public class ProductContentProvider : IContentProvider
{
    private readonly IProductService _productService;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly ILanguageService _languageService;
    private readonly IWorkContext _workContext;

    public ProductContentProvider(IProductService productService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ILanguageService languageService,
        IWorkContext workContext)
    {
        _productService = productService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _languageService = languageService;
        _workContext = workContext;
    }

    public ContentType ContentType => ContentType.Product;

    public async Task<IList<ContentCandidateDto>> FindCandidatesAsync(CandidateQuery query, AeoContentRefresherSettings settings)
    {
        if (!settings.EnableProducts)
            return new List<ContentCandidateDto>();

        var excluded = ContentProviderHelper.ParseExcludedIds(settings.ExcludedEntityIds);
        var limit = Math.Min(Math.Max(query.Limit, 1), 200);
        var categoryIds = query.CategoryId > 0 ? new List<int> { query.CategoryId } : null;

        var products = await _productService.SearchProductsAsync(
            storeId: query.StoreId,
            categoryIds: categoryIds,
            visibleIndividuallyOnly: true,
            pageIndex: 0,
            pageSize: int.MaxValue,
            overridePublished: true);

        var workingLanguage = await _workContext.GetWorkingLanguageAsync();
        var primaryLanguageId = query.LanguageId > 0 ? query.LanguageId : workingLanguage.Id;

        var languages = settings.ScanAllLanguages
            ? await _languageService.GetAllLanguagesAsync(showHidden: true)
            : new List<Nop.Core.Domain.Localization.Language>
            {
                await _languageService.GetLanguageByIdAsync(primaryLanguageId) ?? workingLanguage
            };

        var fields = new[] { "FullDescription", "ShortDescription" };
        var results = new List<ContentCandidateDto>();

        foreach (var product in products)
        {
            if (excluded.Contains(product.Id))
                continue;

            var lastDate = product.UpdatedOnUtc != default ? product.UpdatedOnUtc : product.CreatedOnUtc;
            if (!ContentProviderHelper.IsOlderThan(lastDate, query, settings))
                continue;

            foreach (var language in languages.Where(l => l != null))
            {
                foreach (var field in fields)
                {
                    var body = field == "FullDescription"
                        ? await _localizationService.GetLocalizedAsync(product, p => p.FullDescription, language.Id)
                        : await _localizationService.GetLocalizedAsync(product, p => p.ShortDescription, language.Id);

                    if (string.IsNullOrWhiteSpace(body))
                        continue;

                    var localizedName = await _localizationService.GetLocalizedAsync(product, p => p.Name, language.Id);
                    results.Add(new ContentCandidateDto
                    {
                        EntityId = product.Id,
                        ContentType = nameof(ContentType.Product),
                        Title = ContentProviderHelper.ResolveDisplayTitle(localizedName, product.Name, product.Sku),
                        LanguageId = language.Id,
                        ContentField = field,
                        LastDate = lastDate,
                        AdminEditUrl = string.Format(AeoContentRefresherDefaults.ProductEditUrl, product.Id)
                    });

                    if (results.Count >= limit)
                        return results;
                }
            }
        }

        return results;
    }

    public async Task<ContentSnapshot> GetSnapshotAsync(ContentCandidateDto candidate)
    {
        var product = await _productService.GetProductByIdAsync(candidate.EntityId)
                      ?? throw new InvalidOperationException($"Product {candidate.EntityId} not found.");
        var languageId = await ResolveLanguageIdAsync(candidate.LanguageId);

        string body;
        if (candidate.ContentField == "ShortDescription")
            body = await _localizationService.GetLocalizedAsync(product, p => p.ShortDescription, languageId);
        else
            body = await _localizationService.GetLocalizedAsync(product, p => p.FullDescription, languageId);

        var title = await _localizationService.GetLocalizedAsync(product, p => p.Name, languageId) ?? product.Name;
        var lastDate = product.UpdatedOnUtc != default ? product.UpdatedOnUtc : product.CreatedOnUtc;

        return new ContentSnapshot
        {
            Title = title,
            Body = body ?? string.Empty,
            ContentField = candidate.ContentField,
            LastRelevantDate = lastDate
        };
    }

    public async Task PublishAsync(ContentCandidateDto candidate, string finalBody, PublishOptions options)
    {
        var product = await _productService.GetProductByIdAsync(candidate.EntityId)
                      ?? throw new InvalidOperationException($"Product {candidate.EntityId} not found.");
        var languageId = await ResolveLanguageIdAsync(candidate.LanguageId);

        if (candidate.ContentField == "ShortDescription")
            await _localizedEntityService.SaveLocalizedValueAsync(product, p => p.ShortDescription, finalBody, languageId);
        else
            await _localizedEntityService.SaveLocalizedValueAsync(product, p => p.FullDescription, finalBody, languageId);

        if (options.UpdateContentDate)
        {
            product.UpdatedOnUtc = DateTime.UtcNow;
            await _productService.UpdateProductAsync(product);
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

        throw new InvalidOperationException("Cannot publish localized product content because no valid language is available.");
    }
}
