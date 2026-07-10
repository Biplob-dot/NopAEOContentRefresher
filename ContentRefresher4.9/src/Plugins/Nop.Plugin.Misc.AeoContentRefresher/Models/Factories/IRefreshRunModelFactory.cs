using Nop.Plugin.Misc.AeoContentRefresher.Models;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models.Factories;

public interface IRefreshRunModelFactory
{
    Task<RefreshRunListModel> PrepareRefreshRunListModelAsync(RefreshRunSearchModel searchModel);
    Task<RefreshRunSearchModel> PrepareRefreshRunSearchModelAsync(RefreshRunSearchModel searchModel);
}
