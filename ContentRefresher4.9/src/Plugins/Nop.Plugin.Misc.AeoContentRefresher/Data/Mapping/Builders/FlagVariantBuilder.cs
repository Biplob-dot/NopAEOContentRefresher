using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Mapping.Builders;

public class FlagVariantBuilder : NopEntityBuilder<FlagVariant>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(FlagVariant.FlagId)).AsInt32().NotNullable()
            .WithColumn(nameof(FlagVariant.VariantIndex)).AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn(nameof(FlagVariant.Suggestion)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(FlagVariant.Rationale)).AsString(int.MaxValue).Nullable()
            .WithColumn(nameof(FlagVariant.IsSelected)).AsBoolean().NotNullable().WithDefaultValue(false);
    }
}
