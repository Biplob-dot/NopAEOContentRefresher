using FluentMigrator;
using Nop.Core.Domain.Catalog;
using Nop.Data.Extensions;
using Nop.Data.Migrations;

namespace Nop.Data.Migrations
{
    [NopMigration("2026-05-06 00:00:00", "Add Feature and ProductFeatureMapping tables")]
    public class AddFeatureTables : AutoReversingMigration
    {
        public override void Up()
        {
            Create.TableFor<Feature>();
            Create.TableFor<ProductFeatureMapping>();
        }
    }
}