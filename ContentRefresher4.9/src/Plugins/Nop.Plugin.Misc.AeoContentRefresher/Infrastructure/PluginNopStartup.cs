using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.AeoContentRefresher.Models.Factories;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Analytics;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Content;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Llm;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Refresh;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Studio;

namespace Nop.Plugin.Misc.AeoContentRefresher.Infrastructure;

public class PluginNopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient(AeoContentRefresherDefaults.LlmHttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(120);
        });

        services.AddScoped<IScannerService, ScannerService>();
        services.AddScoped<OpenAiProviderAdapter>();
        services.AddScoped<AnthropicProviderAdapter>();
        services.AddScoped<PerplexityProviderAdapter>();
        services.AddScoped<GroqProviderAdapter>();

        // ▲ v3 — PromptComposer must be registered before LlmSuggesterService
        services.AddScoped<IPromptComposerService, PromptComposerService>();
        services.AddScoped<ISuggestionQualityScorer, SuggestionQualityScorer>();
        services.AddScoped<IVariantService, VariantService>();
        services.AddScoped<IUsageEventService, UsageEventService>();
        services.AddScoped<ILlmBudgetService, LlmBudgetService>();
        services.AddScoped<ISnoozeService, SnoozeService>();

        // ▲ v4 — Freshness Console
        services.AddScoped<IHealthScoreService, HealthScoreService>();
        services.AddScoped<IScanSignalService, ScanSignalService>();
        services.AddScoped<IDismissService, DismissService>();
        services.AddScoped<ICandidateReviewService, CandidateReviewService>();
        services.AddScoped<IFreshnessDashboardService, FreshnessDashboardService>();

        services.AddScoped<ILlmSuggesterService, LlmSuggesterService>();
        services.AddScoped<IInlineDiffService, InlineDiffService>();
        services.AddScoped<IRefreshRunService, RefreshRunService>();
        services.AddScoped<IContentRefresherService, ContentRefresherService>();
        services.AddScoped<IRefreshRunModelFactory, RefreshRunModelFactory>();
        services.AddScoped<ContentProviderRegistry>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        services.AddScoped<IContentScorerService, ContentScorerService>();
        services.AddScoped<IContentStudioService, ContentStudioService>();

        services.AddScoped<IContentProvider, BlogPostContentProvider>();
        services.AddScoped<IContentProvider, NewsItemContentProvider>();
        services.AddScoped<IContentProvider, TopicContentProvider>();
        services.AddScoped<IContentProvider, ProductContentProvider>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3000;
}
