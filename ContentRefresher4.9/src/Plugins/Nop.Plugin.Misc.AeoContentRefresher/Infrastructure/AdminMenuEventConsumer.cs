using Nop.Core;
using Nop.Plugin.Misc.AeoContentRefresher.Security;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.AeoContentRefresher.Infrastructure;

public class AdminMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private readonly IPluginManager<IPlugin> _pluginManager;
    private readonly IPermissionService _permissionService;
    private readonly ILocalizationService _localizationService;
    private readonly IWebHelper _webHelper;

    public AdminMenuEventConsumer(IPluginManager<IPlugin> pluginManager,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        IWebHelper webHelper)
    {
        _pluginManager = pluginManager;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _webHelper = webHelper;
    }

    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        if (!await _permissionService.AuthorizeAsync(AeoContentRefresherDefaults.Permissions.Manage))
            return;

        var plugin = await _pluginManager.LoadPluginBySystemNameAsync(AeoContentRefresherDefaults.SystemName);
        if (plugin == null)
            return;

        var baseUrl = _webHelper.GetStoreLocation();
        var menu = new AdminMenuItem
        {
            SystemName = AeoContentRefresherDefaults.AdminMenuSystemNames.Root,
            Title = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Menu"),
            IconClass = "fas fa-sync",
            ChildNodes = new List<AdminMenuItem>
            {
                new()
                {
                    SystemName = AeoContentRefresherDefaults.AdminMenuSystemNames.Dashboard,
                    Title = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Dashboard"),
                    Url = $"{baseUrl}Admin/AeoContentRefresher/Dashboard",
                    IconClass = "far fa-circle"
                },
                new()
                {
                    SystemName = AeoContentRefresherDefaults.AdminMenuSystemNames.Review,
                    Title = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Review"),
                    Url = $"{baseUrl}Admin/AeoContentRefresher/Review",
                    IconClass = "far fa-circle"
                },
                new()
                {
                    SystemName = AeoContentRefresherDefaults.AdminMenuSystemNames.Log,
                    Title = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Log"),
                    Url = $"{baseUrl}Admin/AeoContentRefresher/Log",
                    IconClass = "far fa-circle"
                },
                new()
                {
                    SystemName = AeoContentRefresherDefaults.AdminMenuSystemNames.Analytics,
                    Title = await _localizationService.GetResourceAsync("Plugins.Misc.AeoContentRefresher.Analytics"),
                    Url = $"{baseUrl}Admin/AeoContentRefresher/Analytics",
                    IconClass = "fas fa-chart-line"
                }
            }
        };

        eventMessage.RootMenuItem.InsertAfter("Blog posts", menu);
    }
}
