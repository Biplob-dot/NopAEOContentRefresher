using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Migrations;

[NopMigration("2025-06-01 00:00:01",
    "AEO Content Refresher schema",
    MigrationProcessType.Installation)]
public class SchemaMigration : AutoReversingMigration
{
    public override void Up()
    {
        // ------------------------------------------------------------------
        // Tables
        // ------------------------------------------------------------------

        Create.TableFor<RefreshRun>();

        Create.TableFor<RefreshFlag>();

        Create.TableFor<FlagVariant>();

        Create.TableFor<UsageEvent>();

        // ------------------------------------------------------------------
        // Indexes
        // ------------------------------------------------------------------

        Create.Index("IX_AeoCr_RefreshRun_ContentType_EntityId")
            .OnTable("AeoCr_RefreshRun")
            .OnColumn(nameof(RefreshRun.ContentType)).Ascending()
            .OnColumn(nameof(RefreshRun.EntityId)).Ascending();

        Create.Index("IX_AeoCr_RefreshRun_Status")
            .OnTable("AeoCr_RefreshRun")
            .OnColumn(nameof(RefreshRun.Status)).Ascending();

        Create.Index("IX_AeoCr_RefreshRun_CreatedOnUtc")
            .OnTable("AeoCr_RefreshRun")
            .OnColumn(nameof(RefreshRun.CreatedOnUtc)).Descending();

        Create.Index("IX_AeoCr_FlagVariant_FlagId")
            .OnTable("AeoCr_FlagVariant")
            .OnColumn(nameof(FlagVariant.FlagId)).Ascending();

        Create.Index("IX_AeoCr_UsageEvent_RunId")
            .OnTable("AeoCr_UsageEvent")
            .OnColumn(nameof(UsageEvent.RunId)).Ascending();

        Create.Index("IX_AeoCr_UsageEvent_OccurredOnUtc")
            .OnTable("AeoCr_UsageEvent")
            .OnColumn(nameof(UsageEvent.OccurredOnUtc)).Descending();
    }
}