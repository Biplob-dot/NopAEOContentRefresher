using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Mapping.Builders;

public class UsageEventBuilder : NopEntityBuilder<UsageEvent>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(UsageEvent.RunId)).AsInt32().NotNullable()
            .WithColumn(nameof(UsageEvent.Provider)).AsString(40).Nullable()
            .WithColumn(nameof(UsageEvent.Model)).AsString(100).Nullable()
            .WithColumn(nameof(UsageEvent.InputTokens)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(UsageEvent.OutputTokens)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(UsageEvent.EstimatedCostUsd)).AsDecimal(10, 6).NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(UsageEvent.OccurredOnUtc)).AsDateTime2().NotNullable();
    }
}
