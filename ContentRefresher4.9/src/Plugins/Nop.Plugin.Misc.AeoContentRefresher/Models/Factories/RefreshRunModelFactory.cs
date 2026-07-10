using Nop.Plugin.Misc.AeoContentRefresher.Models;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Audit;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Content;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Web.Framework.Models.Extensions;

namespace Nop.Plugin.Misc.AeoContentRefresher.Models.Factories;

public class RefreshRunModelFactory : IRefreshRunModelFactory
{
    private readonly IRefreshRunService _refreshRunService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ICustomerService _customerService;
    private readonly ContentProviderRegistry _registry;

    public RefreshRunModelFactory(IRefreshRunService refreshRunService,
        IDateTimeHelper dateTimeHelper,
        ICustomerService customerService,
        ContentProviderRegistry registry)
    {
        _refreshRunService = refreshRunService;
        _dateTimeHelper = dateTimeHelper;
        _customerService = customerService;
        _registry = registry;
    }

    public Task<RefreshRunSearchModel> PrepareRefreshRunSearchModelAsync(RefreshRunSearchModel searchModel)
    {
        searchModel.SetGridPageSize();
        if (searchModel.Length <= 0)
            searchModel.Length = 10;

        return Task.FromResult(searchModel);
    }

    public async Task<RefreshRunListModel> PrepareRefreshRunListModelAsync(RefreshRunSearchModel searchModel)
    {
        var runs = await _refreshRunService.ListRunsAsync(
            searchModel.StatusFilter,
            searchModel.ContentTypeFilter,
            searchModel.DateFromUtc,
            searchModel.DateToUtc,
            searchModel.Page - 1,
            searchModel.PageSize);

        return await new RefreshRunListModel().PrepareToGridAsync(searchModel, runs, () =>
        {
            return runs.SelectAwait(async run =>
            {
                var title = $"{run.ContentType} #{run.EntityId}";
                try
                {
                    var provider = _registry.Get(run.ContentType);
                    var snap = await provider.GetSnapshotAsync(new Domain.ContentCandidateDto
                    {
                        EntityId = run.EntityId,
                        LanguageId = run.LanguageId,
                        ContentField = run.ContentField,
                        ContentType = run.ContentType
                    });
                    title = snap.Title;
                }
                catch
                {
                    // ignored
                }

                string triggeredBy = "Scheduled Task";
                if (run.CustomerId.HasValue)
                {
                    var customer = await _customerService.GetCustomerByIdAsync(run.CustomerId.Value);
                    triggeredBy = customer?.Email ?? $"Customer #{run.CustomerId}";
                }

                return new RefreshRunModel
                {
                    Id = run.Id,
                    ContentType = run.ContentType,
                    Title = title,
                    Status = run.Status,
                    Mode = run.Mode,
                    FlagsCount = run.FlagsCount,
                    AcceptedCount = run.AcceptedCount,
                    CreatedOn = (await _dateTimeHelper.ConvertToUserTimeAsync(run.CreatedOnUtc, DateTimeKind.Utc)).ToString("g"),
                    CompletedOn = run.CompletedOnUtc.HasValue
                        ? (await _dateTimeHelper.ConvertToUserTimeAsync(run.CompletedOnUtc.Value, DateTimeKind.Utc)).ToString("g")
                        : string.Empty,
                    TriggeredBy = triggeredBy,
                    // ▲ v3
                    Tone              = run.Tone,
                    EstimatedCostUsd  = run.EstimatedCostUsd,
                    DurationMs        = run.DurationMs,
                    RunNotes          = run.RunNotes
                };
            });
        });
    }
}
