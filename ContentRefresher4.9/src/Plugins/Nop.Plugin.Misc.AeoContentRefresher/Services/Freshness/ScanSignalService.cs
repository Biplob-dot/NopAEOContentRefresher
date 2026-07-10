using System.Text.Json;
using System.Text.RegularExpressions;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Misc.AeoContentRefresher.Domain;
using Nop.Plugin.Misc.AeoContentRefresher.Domain.Enums;
using Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;
using Nop.Services.Catalog;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Freshness;

public class ScanSignalService : IScanSignalService
{
    private static readonly IReadOnlyList<ScanSignalDefinition> Definitions = new List<ScanSignalDefinition>
    {
        new() { Id = "out_of_stock", Name = "Out of stock", Description = "flags products with zero available inventory", Category = "Commerce", DefaultWeight = 9, ScannerCategoryKey = "Commerce" },
        new() { Id = "price_unchanged", Name = "Price unchanged", Description = "price hasn't moved in N days", Category = "Commerce", DefaultWeight = 4, ThresholdKind = "days", DefaultThreshold = 90 },
        new() { Id = "thin_description", Name = "Thin description", Description = "body below word-count threshold", Category = "Title & Description", DefaultWeight = 7, ThresholdKind = "words", DefaultThreshold = 120 },
        new() { Id = "title_too_short", Name = "Title too short", Description = "fewer than N characters", Category = "Title & Description", DefaultWeight = 3, ThresholdKind = "chars", DefaultThreshold = 30 },
        new() { Id = "no_faq_schema", Name = "No FAQ / Q&A schema", Description = "missing structured answers LLMs cite", Category = "AEO / Answer-readiness", DefaultWeight = 8, ScannerCategoryKey = "StatPhrases" },
        new() { Id = "no_product_schema", Name = "Missing Product schema", Description = "no structured product markup", Category = "AEO / Answer-readiness", DefaultWeight = 6, ScannerCategoryKey = "Novelty" },
        new() { Id = "past_year", Name = "Past year reference", Description = "content references a prior calendar year", Category = "Title & Description", DefaultWeight = 6, ScannerCategoryKey = "PastYear" },
        new() { Id = "explicit_date", Name = "Explicit date", Description = "dated phrases that may be stale", Category = "Title & Description", DefaultWeight = 5, ScannerCategoryKey = "ExplicitDate" },
        new() { Id = "relative_time", Name = "Relative time", Description = "phrases like 'recently' or 'this week'", Category = "Title & Description", DefaultWeight = 4, ScannerCategoryKey = "RelativeTime" }
    };

    private readonly IScannerService _scanner;
    private readonly IProductService _productService;
    private readonly ISettingService _settingService;

    public ScanSignalService(IScannerService scanner, IProductService productService, ISettingService settingService)
    {
        _scanner = scanner;
        _productService = productService;
        _settingService = settingService;
    }

    public IReadOnlyList<ScanSignalDefinition> GetDefinitions() => Definitions;

    public IList<ScanSignalStateDto> GetStates(AeoContentRefresherSettings settings)
    {
        var overrides = LoadOverrides(settings.ScanSignalsJson);
        var enabledCategories = ParseEnabledCategories(settings.EnabledCategoriesJson);

        return Definitions.Select(def =>
        {
            overrides.TryGetValue(def.Id, out var o);
            var enabled = o?.Enabled ?? (string.IsNullOrEmpty(def.ScannerCategoryKey) || enabledCategories.Contains(def.ScannerCategoryKey));
            return new ScanSignalStateDto
            {
                Id = def.Id,
                Name = def.Name,
                Description = def.Description,
                Category = def.Category,
                Enabled = enabled,
                Weight = o?.Weight ?? def.DefaultWeight,
                ThresholdKind = def.ThresholdKind,
                Threshold = o?.Threshold ?? def.DefaultThreshold
            };
        }).ToList();
    }

    public async Task SaveStatesAsync(AeoContentRefresherSettings settings, IList<ScanSignalStateDto> states, int storeScope)
    {
        var map = states?.ToDictionary(s => s.Id, s => new SignalOverride
        {
            Enabled = s.Enabled,
            Weight = s.Weight,
            Threshold = s.Threshold
        }) ?? new Dictionary<string, SignalOverride>();

        settings.ScanSignalsJson = JsonSerializer.Serialize(map);

        var categoryKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in Definitions.Where(d => !string.IsNullOrEmpty(d.ScannerCategoryKey)))
        {
            var state = states?.FirstOrDefault(s => s.Id == def.Id);
            if (state?.Enabled == true)
                categoryKeys.Add(def.ScannerCategoryKey);
        }

        settings.EnabledCategoriesJson = JsonSerializer.Serialize(categoryKeys.OrderBy(x => x).ToList());
        await _settingService.SaveSettingAsync(settings);
    }

    public async Task<IList<FlagChipDto>> EvaluateAsync(
        ContentCandidateDto candidate,
        ContentSnapshot snapshot,
        AeoContentRefresherSettings settings)
    {
        var states = GetStates(settings).Where(s => s.Enabled).ToList();
        var chips = new List<FlagChipDto>();
        var body = snapshot?.Body ?? string.Empty;
        var title = snapshot?.Title ?? candidate.Title ?? string.Empty;
        var scannerFlags = _scanner.Scan(body, snapshot?.LastRelevantDate ?? candidate.LastDate, settings);

        foreach (var state in states)
        {
            var def = Definitions.First(d => d.Id == state.Id);
            switch (state.Id)
            {
                case "out_of_stock" when candidate.ContentType == nameof(ContentType.Product):
                {
                    var product = await _productService.GetProductByIdAsync(candidate.EntityId);
                    if (product != null && product.ManageInventoryMethod != ManageInventoryMethod.DontManageStock
                        && product.StockQuantity <= 0)
                        chips.Add(Chip("Out of stock", "red", state.Weight));
                    break;
                }
                case "price_unchanged" when candidate.ContentType == nameof(ContentType.Product):
                {
                    var product = await _productService.GetProductByIdAsync(candidate.EntityId);
                    var days = state.Threshold ?? 90;
                    if (product != null && (DateTime.UtcNow - (product.UpdatedOnUtc != default ? product.UpdatedOnUtc : product.CreatedOnUtc)).TotalDays > days)
                        chips.Add(Chip($"Price stale {days}d", "amber", state.Weight));
                    break;
                }
                case "thin_description":
                {
                    var words = body.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    var min = state.Threshold ?? 120;
                    if (words < min)
                        chips.Add(Chip("Thin description", "red", state.Weight));
                    break;
                }
                case "title_too_short":
                {
                    var min = state.Threshold ?? 30;
                    if (title.Length < min)
                        chips.Add(Chip("Title too short", "amber", state.Weight));
                    break;
                }
                case "no_faq_schema":
                    if (!body.Contains("FAQPage", StringComparison.OrdinalIgnoreCase)
                        && !body.Contains("Question", StringComparison.OrdinalIgnoreCase))
                        chips.Add(Chip("No FAQ schema", "red", state.Weight));
                    break;
                case "no_product_schema" when candidate.ContentType == nameof(ContentType.Product):
                    if (!body.Contains("Product", StringComparison.OrdinalIgnoreCase)
                        && !body.Contains("application/ld+json", StringComparison.OrdinalIgnoreCase))
                        chips.Add(Chip("No Product schema", "red", state.Weight));
                    break;
                default:
                    if (!string.IsNullOrEmpty(def.ScannerCategoryKey))
                    {
                        var match = scannerFlags.FirstOrDefault(f =>
                            string.Equals(f.Category, def.ScannerCategoryKey, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                            chips.Add(Chip(match.CategoryLabel ?? match.Category, "amber", state.Weight));
                    }
                    break;
            }
        }

        foreach (var flag in scannerFlags.Take(3))
        {
            if (chips.Any(c => c.Text.Contains(flag.CategoryLabel ?? flag.Category, StringComparison.OrdinalIgnoreCase)))
                continue;
            chips.Add(Chip(flag.CategoryLabel ?? flag.Reason ?? flag.Category, "amber", 4));
        }

        return chips;
    }

    private static FlagChipDto Chip(string text, string severity, int weight) =>
        new() { Text = text, Severity = severity, Weight = weight };

    private static HashSet<string> ParseEnabledCategories(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var list = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            return new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static Dictionary<string, SignalOverride> LoadOverrides(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, SignalOverride>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, SignalOverride>>(json)
                   ?? new Dictionary<string, SignalOverride>();
        }
        catch
        {
            return new Dictionary<string, SignalOverride>();
        }
    }

    private sealed class SignalOverride
    {
        public bool Enabled { get; set; }
        public int Weight { get; set; }
        public int? Threshold { get; set; }
    }
}
