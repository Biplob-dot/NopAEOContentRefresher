using FluentMigrator.Builders.Create.Table;
using Nop.Core.Domain.Catalog;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;

namespace Nop.Data.Mapping.Builders.Catalog
{
    /// <summary>
    /// Defines the join table between Products and Features
    /// </summary>
    public class ProductFeatureMappingBuilder : NopEntityBuilder<ProductFeatureMapping>
    {
        public override void MapEntity(CreateTableExpressionBuilder table)
        {
            table
                .WithColumn(nameof(ProductFeatureMapping.ProductId))
                    .AsInt32()
                    .NotNullable()
                    .ForeignKey<Product>()
                .WithColumn(nameof(ProductFeatureMapping.FeatureId))
                    .AsInt32()
                    .NotNullable()
                    .ForeignKey<Feature>();
        }
    }
}