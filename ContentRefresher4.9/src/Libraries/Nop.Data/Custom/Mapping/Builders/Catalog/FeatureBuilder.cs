using FluentMigrator.Builders.Create.Table;
using Nop.Core.Domain.Catalog;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;

namespace Nop.Data.Mapping.Builders.Catalog
{
    /// <summary>
    /// Defines the database table structure for the Feature entity
    /// </summary>
    public class FeatureBuilder : NopEntityBuilder<Feature>
    {
        public override void MapEntity(CreateTableExpressionBuilder table)
        {
            table
                .WithColumn(nameof(Feature.Name))
                    .AsString(400)
                    .NotNullable()
                .WithColumn(nameof(Feature.Description))
                    .AsString(int.MaxValue)
                    .Nullable();
        }
    }
}