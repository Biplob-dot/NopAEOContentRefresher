using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Catalog;

/// <summary>
/// What the Feature list/create/edit views will bind to
/// </summary>
public record FeatureModel : BaseNopEntityModel
{
    [NopResourceDisplayName("Admin.Catalog.Features.Fields.Name")]
    [Required]
    public string Name { get; set; }

    [NopResourceDisplayName("Admin.Catalog.Features.Fields.Description")]
    public string Description { get; set; }
}

/// <summary>
/// Wraps a list of FeatureModel for the list/search page
/// Used by nopCommerce's DataTables grid system
/// </summary>
public record FeatureListModel : BasePagedListModel<FeatureModel>
{
}

/// <summary>
/// What the search form on the list page binds to
/// </summary>
public record FeatureSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("Admin.Catalog.Features.Search.Name")]
    public string SearchName { get; set; }
}