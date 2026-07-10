using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Services.Catalog;
using Nop.Web.Areas.Admin.Factories;

namespace Nop.Web.Infrastructure;

/// <summary>
/// Registers all extended/custom services without touching nopCommerce core files
/// </summary>
public class ExtendedNopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Register our custom Feature service
        services.AddScoped<IFeatureService, FeatureService>();

        // Register our custom Feature model factory (we'll build this next)
        services.AddScoped<IFeatureModelFactory, FeatureModelFactory>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    /// <summary>
    /// Order must be HIGHER than the core NopStartup (which is 2002)
    /// so our registrations run after and can override if needed
    /// </summary>
    public int Order => 3000;
}