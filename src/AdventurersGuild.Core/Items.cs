using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>The kinds of item (chosen, owner may change): contraband, loot, a curio (a "significant item"), a tool.</summary>
public enum ItemKind { Contraband, Loot, Curio, Tool }

/// <summary>One catalogue entry. <see cref="Value"/> is the base value in gold (MOCK).</summary>
public sealed record ItemDef(string Id, string Name, ItemKind Kind, int Value, string Description);

/// <summary>
/// The item catalogue. DATA, not code: <c>Data/mock_items.json</c> (embedded). Every item, value and the Storehouse capacity are MOCK
/// placeholders chosen by a worker; the owner said only that items exist and that Storehouses hold them
/// (docs/features/guild-assets.md). Items stack by id: a stack is an id and a quantity, each unit of an item takes one unit of capacity.
/// </summary>
public sealed class ItemCatalogue
{
    public const string ResourceName = "AdventurersGuild.Core.mock_items.json";

    readonly Dictionary<string, ItemDef> _byId = new(StringComparer.Ordinal);

    public ItemCatalogue(IEnumerable<ItemDef> items, int storehouseCapacity)
    {
        if (storehouseCapacity < 1) throw new FormatException("storehouseCapacity must be 1 or more.");
        StorehouseCapacity = storehouseCapacity;
        Items = items.ToList();
        for (int i = 0; i < Items.Count; i++)
        {
            var d = Items[i];
            if (string.IsNullOrWhiteSpace(d.Id)) throw new FormatException($"items[{i}].id: an item needs an id.");
            if (string.IsNullOrWhiteSpace(d.Name)) throw new FormatException($"items[{i}].name: an item needs a name.");
            if (d.Value < 0) throw new FormatException($"items[{i}].value: must not be negative.");
            if (!_byId.TryAdd(d.Id, d)) throw new FormatException($"items[{i}].id: duplicate item '{d.Id}'.");
        }
    }

    /// <summary>Item units one Storehouse holds (MOCK 40).</summary>
    public int StorehouseCapacity { get; }

    /// <summary>Every item, in file order (the order stacks are listed in).</summary>
    public IReadOnlyList<ItemDef> Items { get; }

    public ItemDef? Find(string? id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

    /// <summary>Position of an item in the file; used to list stacks in a fixed order.</summary>
    public int IndexOf(string id) { for (int i = 0; i < Items.Count; i++) if (Items[i].Id == id) return i; return -1; }

    static readonly Lazy<ItemCatalogue> _default = new(() => FromJson(ReadResource(ResourceName)));

    /// <summary>The catalogue from the embedded <c>mock_items.json</c>.</summary>
    public static ItemCatalogue Default => _default.Value;

    internal static string ReadResource(string name)
    {
        using var stream = typeof(ItemCatalogue).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded resource {name} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>Reads <c>{"storehouseCapacity": 40, "items": [{"id", "name", "kind", "value", "description"}]}</c>; errors name the path.</summary>
    public static ItemCatalogue FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new FormatException("The item file must be a JSON object.");
        if (!root.TryGetProperty("storehouseCapacity", out var cap) || cap.ValueKind != JsonValueKind.Number || !cap.TryGetInt32(out int capacity))
            throw new FormatException("storehouseCapacity: a whole number is required.");
        if (!root.TryGetProperty("items", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("items: an array is required.");
        var list = new List<ItemDef>();
        int n = 0;
        foreach (var e in arr.EnumerateArray())
        {
            string At(string f) => $"items[{n}].{f}";
            string Str(string f) => e.TryGetProperty(f, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : throw new FormatException($"{At(f)}: a string is required.");
            string kindText = Str("kind");
            if (!Enum.TryParse<ItemKind>(kindText, false, out var kind) || !Enum.IsDefined(kind))
                throw new FormatException($"{At("kind")}: '{kindText}' is not one of {string.Join(", ", Enum.GetNames<ItemKind>())}.");
            if (!e.TryGetProperty("value", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int value))
                throw new FormatException($"{At("value")}: a whole number is required.");
            string description = e.TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : "";
            list.Add(new ItemDef(Str("id"), Str("name"), kind, value, description));
            n++;
        }
        return new ItemCatalogue(list, capacity);
    }
}

/// <summary>
/// The per-district supplier stock list (MOCK): the contraband item ids a supplier in that district can deal in. DATA, not code:
/// <c>game/data/district_stock.json</c> (embedded). A district with no entry has no supplier to make contact with.
/// </summary>
public sealed class DistrictStock
{
    public const string ResourceName = "AdventurersGuild.Core.district_stock.json";

    readonly Dictionary<string, IReadOnlyList<string>> _byDistrict = new(StringComparer.Ordinal);

    public DistrictStock(IReadOnlyDictionary<string, IReadOnlyList<string>> byDistrict, ItemCatalogue? catalogue = null)
    {
        foreach (var (district, items) in byDistrict)
        {
            if (string.IsNullOrWhiteSpace(district)) throw new FormatException("A stock entry needs a districtId.");
            if (items.Count == 0) throw new FormatException($"stock['{district}']: the list of items is empty.");
            if (items.Distinct(StringComparer.Ordinal).Count() != items.Count) throw new FormatException($"stock['{district}']: an item is listed twice.");
            if (catalogue != null)
                foreach (var id in items)
                {
                    var def = catalogue.Find(id) ?? throw new FormatException($"stock['{district}']: unknown item '{id}'.");
                    if (def.Kind != ItemKind.Contraband) throw new FormatException($"stock['{district}']: '{id}' is not Contraband.");
                }
            _byDistrict[district] = items.ToList();
        }
    }

    public IReadOnlyCollection<string> DistrictIds => _byDistrict.Keys;

    /// <summary>The item ids a supplier in the district deals in, in file order; empty when the district has no entry.</summary>
    public IReadOnlyList<string> For(string districtId) => _byDistrict.TryGetValue(districtId, out var l) ? l : Array.Empty<string>();

    /// <summary>No stock anywhere: nobody can be contacted.</summary>
    public static DistrictStock None { get; } = new(new Dictionary<string, IReadOnlyList<string>>());

    static readonly Lazy<DistrictStock> _default = new(() => FromJson(ItemCatalogue.ReadResource(ResourceName), ItemCatalogue.Default));

    /// <summary>The list from the embedded <c>district_stock.json</c>.</summary>
    public static DistrictStock Default => _default.Value;

    /// <summary>Reads <c>{"stock": [{"districtId": "docks", "items": ["smuggled_spirits"]}]}</c>.</summary>
    public static DistrictStock FromJson(string json, ItemCatalogue? catalogue = null)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("stock", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("stock: an array is required.");
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        int n = 0;
        foreach (var e in arr.EnumerateArray())
        {
            string id = e.TryGetProperty("districtId", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : throw new FormatException($"stock[{n}].districtId: a string is required.");
            if (!e.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
                throw new FormatException($"stock[{n}].items: an array is required.");
            if (map.ContainsKey(id)) throw new FormatException($"stock[{n}].districtId: duplicate entry for '{id}'.");
            map[id] = items.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : throw new FormatException($"stock[{n}].items: strings only.")).ToList();
            n++;
        }
        return new DistrictStock(map, catalogue);
    }
}
