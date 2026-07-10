using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models;

public record RefreshRunSearchModel : BaseSearchModel
{
    public new int Page => Length > 0 ? (Start / Length) + 1 : 1;

    public new int PageSize => Length > 0 ? Length : 10;

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.SearchModel.Status")]
    public string StatusFilter { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.SearchModel.ContentType")]
    public string ContentTypeFilter { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.SearchModel.DateFrom")]
    [UIHint("DateNullable")]
    public DateTime? DateFromUtc { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AeoContentRefresher.SearchModel.DateTo")]
    [UIHint("DateNullable")]
    public DateTime? DateToUtc { get; set; }
}
