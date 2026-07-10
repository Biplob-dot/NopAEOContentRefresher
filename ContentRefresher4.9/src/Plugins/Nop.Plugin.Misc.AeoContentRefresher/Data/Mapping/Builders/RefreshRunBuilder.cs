using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Mapping.Builders;

public class RefreshRunBuilder : NopEntityBuilder<RefreshRun>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(RefreshRun.ContentType)).AsString(20).NotNullable()
            .WithColumn(nameof(RefreshRun.EntityId)).AsInt32().NotNullable()
            .WithColumn(nameof(RefreshRun.LanguageId)).AsInt32().NotNullable()
            .WithColumn(nameof(RefreshRun.ContentField)).AsString(40).NotNullable()
            .WithColumn(nameof(RefreshRun.CustomerId)).AsInt32().Nullable()
            .WithColumn(nameof(RefreshRun.Mode)).AsString(20).NotNullable()
            .WithColumn(nameof(RefreshRun.Status)).AsString(20).NotNullable()
            .WithColumn(nameof(RefreshRun.Provider)).AsString(40).Nullable()
            .WithColumn(nameof(RefreshRun.Model)).AsString(100).Nullable()
            .WithColumn(nameof(RefreshRun.OriginalBody)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshRun.FinalBody)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshRun.DiffHtml)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshRun.FlagsCount)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(RefreshRun.AcceptedCount)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(RefreshRun.RejectedCount)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(RefreshRun.Notes)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshRun.CreatedOnUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(RefreshRun.CompletedOnUtc)).AsDateTime2().Nullable();
    }
}
