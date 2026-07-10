using Nop.Core.Domain.Customers;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.AeoContentRefresher.Security;

public class AeoContentRefresherPermissionConfigManager : IPermissionConfigManager
{
    public IList<PermissionConfig> AllConfigs => new List<PermissionConfig>
    {
        new("AEO Content Refresher — Manage", AeoContentRefresherDefaults.Permissions.Manage,
            nameof(StandardPermission.ContentManagement), NopCustomerDefaults.AdministratorsRoleName),
        new("AEO Content Refresher — Publish", AeoContentRefresherDefaults.Permissions.Publish,
            nameof(StandardPermission.ContentManagement), NopCustomerDefaults.AdministratorsRoleName),
        new("AEO Content Refresher — Configure", AeoContentRefresherDefaults.Permissions.Configure,
            nameof(StandardPermission.Configuration), NopCustomerDefaults.AdministratorsRoleName)
    };
}
