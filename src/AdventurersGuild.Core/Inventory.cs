using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>One stack in a Storehouse: the holding, the item id and how many.</summary>
public sealed record InventoryEntry(string HoldingId, string ItemId, int Quantity);

public enum AddOutcome { Stored, NoStorehouseSpace, UnknownItem, InvalidQuantity }

/// <summary>Result of an add: where the stack went when <see cref="Stored"/>.</summary>
public sealed record AddResult(AddOutcome Outcome, string? HoldingId)
{
    public bool Stored => Outcome == AddOutcome.Stored;
}

/// <summary>
/// What the guilds hold in their Storehouses (owner 2026-12-25: "You need an HQ, and can have Storehouses to hold items").
/// Everything else is chosen, MOCK and owner may change (docs/features/guild-assets.md):
/// a Storehouse holds <see cref="ItemCatalogue.StorehouseCapacity"/> item units; items stack by id; the Headquarters holds no items;
/// a stack goes whole into one Storehouse (the one in the wanted district if it has room, else the first Storehouse with room, in the
/// order the guild's holdings were added); a destroyed Storehouse loses its items (the world raises <see cref="WorldState.HoldingLost"/>);
/// items are not moved between Storehouses (not built). Pure state: no randomness, so the same calls give the same result.
/// </summary>
public sealed class StorehouseInventory
{
    /// <summary>The refusal shown where a mission that would yield items cannot start (chosen): no Storehouse, or none with room.</summary>
    public const string NoSpaceText = "No storehouse space";

    readonly WorldState _world;
    // guild id -> holding id -> item id -> quantity (always above 0).
    readonly Dictionary<string, Dictionary<string, Dictionary<string, int>>> _held = new(StringComparer.Ordinal);

    public StorehouseInventory(WorldState world, ItemCatalogue? catalogue = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        Catalogue = catalogue ?? ItemCatalogue.Default;
        _world.HoldingLost += (guild, holding) =>
        {
            if (_held.TryGetValue(guild.Id, out var byHolding) && byHolding.Remove(holding.Id)) Changed?.Invoke();
        };
    }

    public ItemCatalogue Catalogue { get; }

    /// <summary>Item units one Storehouse holds.</summary>
    public int Capacity => Catalogue.StorehouseCapacity;

    /// <summary>Raised after items were added, removed or lost.</summary>
    public event Action? Changed;

    /// <summary>The guild's Storehouses, in the order they were added. Empty for an unknown guild.</summary>
    public IReadOnlyList<Holding> StorehousesOf(string guildId) =>
        _world.FindGuild(guildId)?.Holdings.Where(h => h.Kind == Holding.StorehouseKind).ToList() ?? new List<Holding>();

    Holding? Storehouse(string guildId, string holdingId) => StorehousesOf(guildId).FirstOrDefault(h => h.Id == holdingId);

    Dictionary<string, int>? Stacks(string guildId, string holdingId) =>
        _held.TryGetValue(guildId, out var byHolding) && byHolding.TryGetValue(holdingId, out var s) ? s : null;

    /// <summary>Item units in one Storehouse (0 for a holding that does not exist).</summary>
    public int Used(string guildId, string holdingId) => Stacks(guildId, holdingId)?.Values.Sum() ?? 0;

    /// <summary>Free item units in one Storehouse (0 for a holding that is not a Storehouse of the guild).</summary>
    public int Free(string guildId, string holdingId) => Storehouse(guildId, holdingId) == null ? 0 : Capacity - Used(guildId, holdingId);

    /// <summary>The stacks in one Storehouse, in catalogue order.</summary>
    public IReadOnlyList<InventoryEntry> ItemsIn(string guildId, string holdingId) =>
        (Stacks(guildId, holdingId) ?? new Dictionary<string, int>())
            .OrderBy(kv => Catalogue.IndexOf(kv.Key))
            .Select(kv => new InventoryEntry(holdingId, kv.Key, kv.Value)).ToList();

    /// <summary>Everything the guild holds: its Storehouses in order, each in catalogue order.</summary>
    public IReadOnlyList<InventoryEntry> InventoryOf(string guildId) =>
        StorehousesOf(guildId).SelectMany(h => ItemsIn(guildId, h.Id)).ToList();

    /// <summary>How many of an item the guild holds in all its Storehouses.</summary>
    public int CountOf(string guildId, string itemId) => InventoryOf(guildId).Where(e => e.ItemId == itemId).Sum(e => e.Quantity);

    /// <summary>
    /// The Storehouse a stack of <paramref name="units"/> would go into: the guild's Storehouse in <paramref name="districtId"/> when it has room,
    /// else the first Storehouse with room, else null (no Storehouse, or all full).
    /// </summary>
    public Holding? FindSpace(string guildId, int units, string? districtId = null)
    {
        if (units < 1) return null;
        var all = StorehousesOf(guildId);
        if (districtId != null)
        {
            var here = all.FirstOrDefault(h => h.DistrictId == districtId);
            if (here != null && Free(guildId, here.Id) >= units) return here;
        }
        return all.FirstOrDefault(h => Free(guildId, h.Id) >= units);
    }

    /// <summary>
    /// The reason a mission that would yield <paramref name="units"/> item units cannot start: <see cref="NoSpaceText"/> when no Storehouse has room,
    /// else null (also null for 0 units: a mission that yields no items is never blocked).
    /// </summary>
    public string? StartBlock(string guildId, int units, string? districtId = null) =>
        units < 1 || FindSpace(guildId, units, districtId) != null ? null : NoSpaceText;

    /// <summary>Adds a stack to the Storehouse chosen by <see cref="FindSpace"/>. Refused, and nothing changes, when no Storehouse has room for all of it.</summary>
    public AddResult Add(string guildId, string itemId, int quantity, string? districtId = null)
    {
        var bad = Check(itemId, quantity);
        if (bad != null) return bad;
        var target = FindSpace(guildId, quantity, districtId);
        return target == null ? new AddResult(AddOutcome.NoStorehouseSpace, null) : Put(guildId, target.Id, itemId, quantity);
    }

    /// <summary>Adds a stack to one named Storehouse. Refused when the holding is not a Storehouse of the guild or lacks room for all of it.</summary>
    public AddResult AddTo(string guildId, string holdingId, string itemId, int quantity)
    {
        var bad = Check(itemId, quantity);
        if (bad != null) return bad;
        if (Storehouse(guildId, holdingId) == null || Free(guildId, holdingId) < quantity) return new AddResult(AddOutcome.NoStorehouseSpace, null);
        return Put(guildId, holdingId, itemId, quantity);
    }

    AddResult? Check(string itemId, int quantity)
    {
        if (quantity < 1) return new AddResult(AddOutcome.InvalidQuantity, null);
        if (Catalogue.Find(itemId) == null) return new AddResult(AddOutcome.UnknownItem, null);
        return null;
    }

    AddResult Put(string guildId, string holdingId, string itemId, int quantity)
    {
        if (!_held.TryGetValue(guildId, out var byHolding)) _held[guildId] = byHolding = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        if (!byHolding.TryGetValue(holdingId, out var stacks)) byHolding[holdingId] = stacks = new Dictionary<string, int>(StringComparer.Ordinal);
        stacks[itemId] = (stacks.TryGetValue(itemId, out var q) ? q : 0) + quantity;
        Changed?.Invoke();
        return new AddResult(AddOutcome.Stored, holdingId);
    }

    /// <summary>
    /// Removes <paramref name="quantity"/> of an item from the guild, taking from its Storehouses in order. All or nothing: false, and nothing
    /// changes, when the guild holds fewer than that.
    /// </summary>
    public bool Remove(string guildId, string itemId, int quantity)
    {
        if (quantity < 1 || CountOf(guildId, itemId) < quantity) return false;
        int left = quantity;
        foreach (var h in StorehousesOf(guildId))
        {
            var stacks = Stacks(guildId, h.Id);
            if (stacks == null || !stacks.TryGetValue(itemId, out var have)) continue;
            int take = Math.Min(have, left);
            Take(stacks, itemId, take);
            left -= take;
            if (left == 0) break;
        }
        Changed?.Invoke();
        return true;
    }

    /// <summary>Removes from one named Storehouse. All or nothing.</summary>
    public bool RemoveFrom(string guildId, string holdingId, string itemId, int quantity)
    {
        var stacks = Stacks(guildId, holdingId);
        if (quantity < 1 || stacks == null || !stacks.TryGetValue(itemId, out var have) || have < quantity) return false;
        Take(stacks, itemId, quantity);
        Changed?.Invoke();
        return true;
    }

    static void Take(Dictionary<string, int> stacks, string itemId, int take)
    {
        if (stacks[itemId] == take) stacks.Remove(itemId);
        else stacks[itemId] -= take;
    }
}
