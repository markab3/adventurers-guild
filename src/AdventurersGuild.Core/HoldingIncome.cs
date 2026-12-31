using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>
/// The monthly gold a holding earns its guild at month end, by holding kind. DATA, not code: <c>Data/holding_income.json</c> (embedded).
/// Owner statement 2026-12-30: "HQ grants 80 gold/month." Only the Headquarters has an entry; every other kind earns 0. Paid to every
/// guild that owns the holding (the player's and, chosen, the rivals'), IN ADDITION to the district income (the HQ's district may pay its own).
/// A destroyed holding is gone from its guild, so it stops earning.
/// </summary>
public sealed class HoldingIncomeTable
{
    public const string ResourceName = "AdventurersGuild.Core.holding_income.json";

    readonly Dictionary<string, int> _byKind;

    public HoldingIncomeTable(IReadOnlyDictionary<string, int> byKind)
    {
        ArgumentNullException.ThrowIfNull(byKind);
        _byKind = new Dictionary<string, int>(byKind, StringComparer.Ordinal);
        foreach (var (k, v) in _byKind)
            if (v < 0) throw new FormatException($"Income for '{k}' must not be negative.");
    }

    public IReadOnlyDictionary<string, int> ByKind => _byKind;

    /// <summary>The income of a holding kind (0 for a kind with no entry).</summary>
    public int For(string kind) => _byKind.TryGetValue(kind, out var g) ? g : 0;

    /// <summary>What a guild earns from its holdings at a month end: one entry per holding with income above 0, in holding order. Label = the holding's name.</summary>
    public IReadOnlyList<HoldingIncomeLine> EarnedBy(GuildRecord guild)
    {
        ArgumentNullException.ThrowIfNull(guild);
        var list = new List<HoldingIncomeLine>();
        foreach (var h in guild.Holdings)
        {
            int gold = For(h.Kind);
            if (gold > 0) list.Add(new HoldingIncomeLine(h.Id, h.Name, gold));
        }
        return list;
    }

    static readonly Lazy<HoldingIncomeTable> _default = new(() =>
    {
        using var stream = typeof(HoldingIncomeTable).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The shipped table (Headquarters 80).</summary>
    public static HoldingIncomeTable Default => _default.Value;

    /// <summary>Reads <c>{"byKind": {"Headquarters": 80}}</c>; amounts are whole numbers, 0 or more.</summary>
    public static HoldingIncomeTable FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("byKind", out var k) || k.ValueKind != JsonValueKind.Object) throw new FormatException("Missing object 'byKind'.");
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var p in k.EnumerateObject())
        {
            if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out var v)) throw new FormatException($"Income for '{p.Name}' must be a whole number.");
            map[p.Name] = v;
        }
        return new HoldingIncomeTable(map);
    }
}

/// <summary>Gold one holding yields at a month end: the holding id, its name (the month-end card label) and the amount.</summary>
public sealed record HoldingIncomeLine(string HoldingId, string Label, int Gold);
