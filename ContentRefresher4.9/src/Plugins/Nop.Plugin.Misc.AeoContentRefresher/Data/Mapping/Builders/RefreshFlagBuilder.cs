using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Mapping.Builders;

public class RefreshFlagBuilder : NopEntityBuilder<RefreshFlag>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(RefreshFlag.RunId)).AsInt32().ForeignKey<RefreshRun>()
            .WithColumn(nameof(RefreshFlag.FlagKey)).AsString(40).NotNullable()
            .WithColumn(nameof(RefreshFlag.Category)).AsString(40).NotNullable()
            .WithColumn(nameof(RefreshFlag.CategoryLabel)).AsString(80).Nullable()
            .WithColumn(nameof(RefreshFlag.Phrase)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshFlag.Sentence)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshFlag.Reason)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshFlag.Suggestion)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshFlag.Rationale)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(RefreshFlag.Verdict)).AsString(20).Nullable()
            .WithColumn(nameof(RefreshFlag.Decision)).AsString(20).NotNullable()
            .WithColumn(nameof(RefreshFlag.DecidedByCustomerId)).AsInt32().Nullable()
            .WithColumn(nameof(RefreshFlag.DecidedOnUtc)).AsDateTime2().Nullable();
    }
}
