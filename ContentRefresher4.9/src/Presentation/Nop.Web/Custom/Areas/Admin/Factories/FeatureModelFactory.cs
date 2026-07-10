using System;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Web.Areas.Admin.Models.Catalog;
using Nop.Web.Framework.Models.Extensions;

namespace Nop.Web.Areas.Admin.Factories;

public class FeatureModelFactory : IFeatureModelFactory
{
    #region Fields

    private readonly IFeatureService _featureService;

    #endregion

    #region Constructor

    public FeatureModelFactory(IFeatureService featureService)
    {
        _featureService = featureService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Just initializes the search model with paging defaults.
    /// Simple for now but the pattern allows adding dropdowns later.
    /// </summary>
    public virtual async Task<FeatureSearchModel> PrepareFeatureSearchModelAsync(
        FeatureSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        // Sets default page size for the grid
        searchModel.SetGridPageSize();

        return await Task.FromResult(searchModel);
    }

    /// <summary>
    /// Loads features from the DB and maps them into a paged list model
    /// for the DataTables grid on the list page
    /// </summary>
    public virtual async Task<FeatureListModel> PrepareFeatureListModelAsync(
    FeatureSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var features = await _featureService.GetAllFeaturesAsync();

        // Filter by name if the admin typed something in the search box
        if (!string.IsNullOrEmpty(searchModel.SearchName))
            features = features
                .Where(f => f.Name.Contains(
                    searchModel.SearchName,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

        // PrepareToGrid expects an IPagedList — wrap our list manually
        var pagedFeatures = new PagedList<Feature>(
            features,
            searchModel.Page - 1,   // nopCommerce pages are 1-based, PagedList is 0-based
            searchModel.PageSize);

        return new FeatureListModel().PrepareToGrid(searchModel, pagedFeatures, () =>
            pagedFeatures.Select(f => new FeatureModel
            {
                Id = f.Id,
                Name = f.Name,
                Description = f.Description
            }));
    }

    /// <summary>
    /// Prepares a model for the create or edit form.
    /// If 'feature' is not null, we're editing — map existing values onto the model.
    /// If 'feature' is null, we're creating — return a blank model.
    /// </summary>
    public virtual async Task<FeatureModel> PrepareFeatureModelAsync(
        FeatureModel model, Feature feature)
    {
        if (feature != null)
        {
            // Editing existing — populate model from entity
            model ??= new FeatureModel();
            model.Id = feature.Id;
            model.Name = feature.Name;
            model.Description = feature.Description;
        }

        return await Task.FromResult(model ?? new FeatureModel());
    }

    #endregion
}