using System.Threading.Tasks;
using Nop.Core.Domain.Catalog;
using Nop.Web.Areas.Admin.Models.Catalog;

namespace Nop.Web.Areas.Admin.Factories;

public interface IFeatureModelFactory
{
    /// <summary>
    /// Prepares the search model for the list page
    /// </summary>
    Task<FeatureSearchModel> PrepareFeatureSearchModelAsync(FeatureSearchModel searchModel);

    /// <summary>
    /// Prepares the paged list of features for the DataTables grid
    /// </summary>
    Task<FeatureListModel> PrepareFeatureListModelAsync(FeatureSearchModel searchModel);

    /// <summary>
    /// Prepares a model for creating or editing a feature
    /// </summary>
    Task<FeatureModel> PrepareFeatureModelAsync(FeatureModel model, Feature feature);
}