using Nop.Data.Mapping;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;

namespace Nop.Plugin.Misc.AeoContentRefresher.Data.Mapping;

public class AeoCrNameCompatibility : INameCompatibility
{
    public Dictionary<Type, string> TableNames => new()
    {
        [typeof(RefreshRun)]  = "AeoCr_RefreshRun",
        [typeof(RefreshFlag)] = "AeoCr_RefreshFlag",
        [typeof(FlagVariant)] = "AeoCr_FlagVariant",   // ▲ v3
        [typeof(UsageEvent)]  = "AeoCr_UsageEvent"     // ▲ v3
    };

    public Dictionary<(Type, string), string> ColumnName => new();
}
