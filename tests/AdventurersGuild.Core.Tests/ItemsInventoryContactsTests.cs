using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Card 5 of 7: items, Storehouse inventory and supplier contacts (docs/features/guild-assets.md). Every number is MOCK data.</summary>
public class ItemCatalogueTests
{
    [Fact]
    public void TheShippedCatalogue_HasAboutFourteenItemsOfTheFourKinds_AndCapacity40()
    {
        var c = ItemCatalogue.Default;
        Assert.Equal(14, c.Items.Count);
        Assert.Equal(40, c.StorehouseCapacity);
        Assert.Equal(6, c.Items.Count(i => i.Kind == ItemKind.Contraband));
        Assert.True(c.Items.Any(i => i.Kind == ItemKind.Loot) && c.Items.Any(i => i.Kind == ItemKind.Curio) && c.Items.Any(i => i.Kind == ItemKind.Tool));
        foreach (var name in new[] { "Smuggled Spirits", "Fine Silks", "Forbidden Tomes", "Poppy Tar", "Rare Spices", "Unstamped Coin", "Silver Candlesticks", "Jewelled Goblet", "Merchant's Ledger", "Museum Curio", "Saint's Relic", "Custom Lockpicks" })
            Assert.Contains(c.Items, i => i.Name == name);
        Assert.All(c.Items, i => { Assert.True(i.Value > 0); Assert.NotEmpty(i.Description); Assert.Same(i, c.Find(i.Id)); });
    }

    [Theory]
    [InlineData("{\"items\":[]}", "storehouseCapacity")]
    [InlineData("{\"storehouseCapacity\":0,\"items\":[]}", "storehouseCapacity")]
    [InlineData("{\"storehouseCapacity\":5}", "items")]
    [InlineData("{\"storehouseCapacity\":5,\"items\":[{\"id\":\"a\",\"name\":\"A\",\"kind\":\"Gem\",\"value\":1}]}", "items[0].kind")]
    [InlineData("{\"storehouseCapacity\":5,\"items\":[{\"id\":\"a\",\"name\":\"A\",\"kind\":\"Loot\"}]}", "items[0].value")]
    [InlineData("{\"storehouseCapacity\":5,\"items\":[{\"id\":\"a\",\"name\":\"A\",\"kind\":\"Loot\",\"value\":-1}]}", "items[0].value")]
    [InlineData("{\"storehouseCapacity\":5,\"items\":[{\"id\":\"a\",\"name\":\"A\",\"kind\":\"Loot\",\"value\":1},{\"id\":\"a\",\"name\":\"B\",\"kind\":\"Loot\",\"value\":1}]}", "duplicate")]
    public void TheLoaderRefusesBadData_NamingThePath(string json, string expected) =>
        Assert.Contains(expected, Assert.Throws<FormatException>(() => ItemCatalogue.FromJson(json)).Message);

    [Fact]
    public void TheShippedStockList_OnlyListsContrabandItems_AndCoversGatesDocksAndCoast()
    {
        var s = DistrictStock.Default;
        var map = CityMapDataTests.Map.Value;
        foreach (var id in s.DistrictIds) Assert.NotNull(map.Find(id));
        foreach (var d in map.Districts.Where(d => d.DistrictType is "Gate" or "Docks" or "Coast"))
            Assert.NotEmpty(s.For(d.Id));
        foreach (var id in s.DistrictIds)
            Assert.All(s.For(id), item => Assert.Equal(ItemKind.Contraband, ItemCatalogue.Default.Find(item)!.Kind));
        Assert.Empty(s.For("market"));
    }

    [Fact]
    public void TheStockLoaderRefusesUnknownAndNonContrabandItems()
    {
        var cat = ItemCatalogue.Default;
        Assert.Contains("unknown item", Assert.Throws<FormatException>(() => DistrictStock.FromJson("{\"stock\":[{\"districtId\":\"docks\",\"items\":[\"nope\"]}]}", cat)).Message);
        Assert.Contains("not Contraband", Assert.Throws<FormatException>(() => DistrictStock.FromJson("{\"stock\":[{\"districtId\":\"docks\",\"items\":[\"jewelled_goblet\"]}]}", cat)).Message);
        Assert.Contains("empty", Assert.Throws<FormatException>(() => DistrictStock.FromJson("{\"stock\":[{\"districtId\":\"docks\",\"items\":[]}]}", cat)).Message);
        Assert.Contains("duplicate", Assert.Throws<FormatException>(() => DistrictStock.FromJson("{\"stock\":[{\"districtId\":\"docks\",\"items\":[\"poppy_tar\"]},{\"districtId\":\"docks\",\"items\":[\"poppy_tar\"]}]}", cat)).Message);
    }
}

public class InventoryTests
{
    const string Spirits = "smuggled_spirits", Silks = "fine_silks", Goblet = "jewelled_goblet";

    static (WorldState w, string player) WorldWithStorehouses(params string[] districts)
    {
        var (w, p, _, _) = Arena.World();
        foreach (var d in districts)
            w.AddHolding(p.Id, new Holding(Holding.IdFor(p.Id, Holding.StorehouseKind, d), Holding.StorehouseKind, Holding.StorehouseKind, d));
        return (w, p.Id);
    }

    static string Sh(string guild, string district) => Holding.IdFor(guild, Holding.StorehouseKind, district);

    [Fact]
    public void AnEmptyInventory_HasNothing_AndTheHeadquartersHoldsNoItems()
    {
        var (w, p) = WorldWithStorehouses();
        Assert.Empty(w.Inventory.InventoryOf(p));
        Assert.Empty(w.Inventory.StorehousesOf(p));
        var r = w.Inventory.Add(p, Spirits, 1);   // only the Headquarters: nowhere to put it
        Assert.Equal(AddOutcome.NoStorehouseSpace, r.Outcome);
        Assert.False(w.Inventory.AddTo(p, p + "_hq", Spirits, 1).Stored);
        Assert.Equal(StorehouseInventory.NoSpaceText, w.Inventory.StartBlock(p, 1));
        Assert.Equal("No storehouse space", w.Inventory.StartBlock(p, 1, "docks"));
        Assert.Null(w.Inventory.StartBlock(p, 0));   // a mission with no items is never blocked
    }

    [Fact]
    public void ItemsStackById_AndCountTowardCapacityPerUnit()
    {
        var (w, p) = WorldWithStorehouses("docks");
        Assert.True(w.Inventory.Add(p, Spirits, 5).Stored);
        Assert.True(w.Inventory.Add(p, Spirits, 7).Stored);
        Assert.True(w.Inventory.Add(p, Goblet, 3).Stored);
        var items = w.Inventory.ItemsIn(p, Sh(p, "docks"));
        Assert.Equal(2, items.Count);
        Assert.Equal(12, items.Single(e => e.ItemId == Spirits).Quantity);
        Assert.Equal(15, w.Inventory.Used(p, Sh(p, "docks")));
        Assert.Equal(25, w.Inventory.Free(p, Sh(p, "docks")));
        Assert.Equal(12, w.Inventory.CountOf(p, Spirits));
        Assert.Equal(40, w.Inventory.Capacity);
    }

    [Fact]
    public void ACapacityOf40IsAllowedExactly_AndOneMoreIsRefusedWithNothingChanged()
    {
        var (w, p) = WorldWithStorehouses("docks");
        Assert.True(w.Inventory.Add(p, Spirits, 40).Stored);
        Assert.Equal(0, w.Inventory.Free(p, Sh(p, "docks")));
        var r = w.Inventory.Add(p, Silks, 1);
        Assert.Equal(AddOutcome.NoStorehouseSpace, r.Outcome);
        Assert.False(r.Stored);
        Assert.Equal(40, w.Inventory.Used(p, Sh(p, "docks")));
        Assert.False(w.Inventory.AddTo(p, Sh(p, "docks"), Spirits, 1).Stored);
        Assert.Equal("No storehouse space", w.Inventory.StartBlock(p, 1));
    }

    [Fact]
    public void AStackThatDoesNotFitWhole_IsRefusedNotSplit()
    {
        var (w, p) = WorldWithStorehouses("docks", "marina");
        w.Inventory.Add(p, Spirits, 30);                                  // docks has 10 free
        Assert.True(w.Inventory.Add(p, Silks, 15).Stored);                // does not fit docks: goes whole into marina
        Assert.Equal(15, w.Inventory.Used(p, Sh(p, "marina")));
        Assert.Equal(AddOutcome.NoStorehouseSpace, w.Inventory.Add(p, Silks, 41).Outcome);   // fits no Storehouse
        Assert.Equal(AddOutcome.NoStorehouseSpace, w.Inventory.Add(p, Silks, 26).Outcome);   // marina has 25 free, docks 10
    }

    [Fact]
    public void AStackGoesToTheMissionDistrictStorehouseFirst_ElseTheFirstWithSpace_ElseRefused()
    {
        var (w, p) = WorldWithStorehouses("docks", "marina", "warehouse");
        Assert.Equal(Sh(p, "marina"), w.Inventory.Add(p, Spirits, 3, "marina").HoldingId);     // the district's own
        Assert.Equal(Sh(p, "docks"), w.Inventory.Add(p, Spirits, 3, "market").HoldingId);       // no storehouse in Market: the first one
        Assert.Equal(Sh(p, "docks"), w.Inventory.Add(p, Spirits, 3).HoldingId);                   // no district: the first one
        w.Inventory.Add(p, Silks, 37, "marina");                                                  // marina: 3 + 37 = full
        Assert.Equal(0, w.Inventory.Free(p, Sh(p, "marina")));
        Assert.Equal(Sh(p, "docks"), w.Inventory.Add(p, Spirits, 2, "marina").HoldingId);       // its own is full: the first with space
        w.Inventory.Add(p, Silks, 40 - w.Inventory.Used(p, Sh(p, "docks")), "docks");
        Assert.Equal(Sh(p, "warehouse"), w.Inventory.Add(p, Spirits, 1, "marina").HoldingId);
        w.Inventory.Add(p, Silks, 39, "warehouse");
        Assert.Equal(AddOutcome.NoStorehouseSpace, w.Inventory.Add(p, Spirits, 1, "marina").Outcome);   // all full
        Assert.Equal("No storehouse space", w.Inventory.StartBlock(p, 1, "marina"));
    }

    [Fact]
    public void RemoveTakesFromTheStorehousesInOrder_AllOrNothing()
    {
        var (w, p) = WorldWithStorehouses("docks", "marina");
        w.Inventory.AddTo(p, Sh(p, "docks"), Spirits, 4);
        w.Inventory.AddTo(p, Sh(p, "marina"), Spirits, 6);
        Assert.False(w.Inventory.Remove(p, Spirits, 11));
        Assert.Equal(10, w.Inventory.CountOf(p, Spirits));
        Assert.True(w.Inventory.Remove(p, Spirits, 7));
        Assert.Equal(0, w.Inventory.Used(p, Sh(p, "docks")));
        Assert.Empty(w.Inventory.ItemsIn(p, Sh(p, "docks")));     // an emptied stack disappears
        Assert.Equal(3, w.Inventory.Used(p, Sh(p, "marina")));
        Assert.False(w.Inventory.Remove(p, Spirits, 0));
        Assert.False(w.Inventory.Remove(p, Goblet, 1));
        Assert.True(w.Inventory.RemoveFrom(p, Sh(p, "marina"), Spirits, 3));
        Assert.False(w.Inventory.RemoveFrom(p, Sh(p, "marina"), Spirits, 1));
        Assert.Empty(w.Inventory.InventoryOf(p));
    }

    [Fact]
    public void UnknownItemsAndBadQuantitiesAreRefused()
    {
        var (w, p) = WorldWithStorehouses("docks");
        Assert.Equal(AddOutcome.UnknownItem, w.Inventory.Add(p, "nope", 1).Outcome);
        Assert.Equal(AddOutcome.InvalidQuantity, w.Inventory.Add(p, Spirits, 0).Outcome);
        Assert.Equal(AddOutcome.InvalidQuantity, w.Inventory.Add(p, Spirits, -2).Outcome);
        Assert.Empty(w.Inventory.InventoryOf(p));
    }

    [Fact]
    public void AGuildsItemsAreItsOwn()
    {
        var (w, p) = WorldWithStorehouses("docks");
        var a = w.FindGuild("a")!;
        w.AddHolding("a", new Holding(Holding.IdFor("a", Holding.StorehouseKind, Arena.ADistrict), Holding.StorehouseKind, Holding.StorehouseKind, Arena.ADistrict));
        w.Inventory.Add(p, Spirits, 5);
        w.Inventory.Add("a", Silks, 2);
        Assert.Equal(5, w.Inventory.CountOf(p, Spirits));
        Assert.Equal(0, w.Inventory.CountOf(p, Silks));
        Assert.Equal(2, w.Inventory.CountOf("a", Silks));
        Assert.False(w.Inventory.AddTo("a", Sh(p, "docks"), Silks, 1).Stored);   // not a's Storehouse
    }

    [Fact]
    public void ADestroyedStorehouseLosesItsItems_TheOthersKeepTheirs_AndARebuiltOneStartsEmpty()
    {
        var (w, p) = WorldWithStorehouses("docks", "marina");
        w.Inventory.AddTo(p, Sh(p, "docks"), Spirits, 9);
        w.Inventory.AddTo(p, Sh(p, "marina"), Silks, 4);
        int raised = 0;
        w.Inventory.Changed += () => raised++;
        Assert.True(w.DestroyHolding(p, Sh(p, "docks")));
        Assert.True(raised >= 1);
        Assert.Equal(0, w.Inventory.CountOf(p, Spirits));
        Assert.Equal(4, w.Inventory.CountOf(p, Silks));
        Assert.Empty(w.Inventory.ItemsIn(p, Sh(p, "docks")));
        w.AddHolding(p, new Holding(Sh(p, "docks"), Holding.StorehouseKind, Holding.StorehouseKind, "docks"));   // rebuilt
        Assert.Equal(0, w.Inventory.Used(p, Sh(p, "docks")));
        Assert.Equal(0, w.Inventory.CountOf(p, Spirits));
    }

    [Fact]
    public void AnEliminatedGuildLosesEveryItem()
    {
        var (w, p) = WorldWithStorehouses();
        w.AddHolding("a", new Holding(Holding.IdFor("a", Holding.StorehouseKind, "docks"), Holding.StorehouseKind, Holding.StorehouseKind, "docks"));
        w.Inventory.Add("a", Spirits, 5);
        w.Eliminate(w.FindGuild("a")!, EliminationCause.NoCharacters);
        Assert.Empty(w.Inventory.InventoryOf("a"));
        Assert.Equal(0, w.Inventory.CountOf("a", Spirits));
    }

    [Fact]
    public void TheSameCallsGiveTheSameInventory_AndAStackListsInCatalogueOrder()
    {
        List<string> Run()
        {
            var (w, p) = WorldWithStorehouses("docks", "marina");
            foreach (var (item, q, d) in new[] { (Goblet, 20, "docks"), (Spirits, 15, "marina"), (Silks, 30, "docks"), (Spirits, 9, "docks"), (Goblet, 5, (string?)null) })
                w.Inventory.Add(p, item, q, d);
            w.Inventory.Remove(p, Goblet, 3);
            return w.Inventory.InventoryOf(p).Select(e => $"{e.HoldingId}/{e.ItemId}/{e.Quantity}").ToList();
        }
        var first = Run();
        Assert.Equal(first, Run());
        Assert.Equal(first.OrderBy(x => x.Split('/')[0] == first[0].Split('/')[0] ? 0 : 1).ToList(), first);   // docks first, then marina
        var docks = first.Where(x => x.Contains("docks")).Select(x => x.Split('/')[1]).ToList();
        Assert.Equal(docks.OrderBy(id => ItemCatalogue.Default.IndexOf(id)).ToList(), docks);
    }

    [Fact]
    public void ACustomCapacityIsRead_NotHardCoded()
    {
        var (w, p) = WorldWithStorehouses("docks");
        var small = new StorehouseInventory(w, new ItemCatalogue(ItemCatalogue.Default.Items, 3));
        Assert.True(small.Add(p, Spirits, 3).Stored);
        Assert.False(small.Add(p, Spirits, 1).Stored);
        Assert.Equal(3, small.Capacity);
    }
}

public class SupplierContactTests
{
    static (WorldState w, string player) World()
    {
        var (w, p, _, _) = Arena.World();
        return (w, p.Id);
    }

    [Fact]
    public void AContactBelongsToTheGuildThatMadeIt_HasOneOrTwoContrabandKindsFromTheDistrictStock_AndIsDated()
    {
        var (w, p) = World();
        var r = w.Contacts.MakeContact(p, "docks", new Random(1));
        Assert.True(r.Created);
        var c = r.Contact!;
        Assert.Equal(p, c.GuildId);
        Assert.Equal("docks", c.DistrictId);
        Assert.Equal(w.Today, c.CreatedDate);
        Assert.InRange(c.ItemKinds.Count, 1, 2);
        Assert.Equal(c.ItemKinds.Count, c.ItemKinds.Distinct().Count());
        Assert.All(c.ItemKinds, k => Assert.Contains(k, DistrictStock.Default.For("docks")));
        Assert.Single(w.Contacts.ContactsOf(p));
        Assert.Empty(w.Contacts.ContactsOf("a"));
    }

    [Fact]
    public void ASecondSuccessInTheSameDistrict_AddsNothing_AndSaysAlreadyKnown()
    {
        var (w, p) = World();
        var first = w.Contacts.MakeContact(p, "docks", new Random(7)).Contact!;
        for (int seed = 0; seed < 50; seed++)
        {
            var again = w.Contacts.MakeContact(p, "docks", new Random(seed));
            Assert.Equal(ContactOutcome.AlreadyKnown, again.Outcome);
            Assert.Equal("Already known", again.Text);
            Assert.Same(first, again.Contact);
        }
        Assert.Single(w.Contacts.ContactsOf(p));
        Assert.Equal(first.ItemKinds, w.Contacts.Find(p, "docks")!.ItemKinds);   // no new item kind
    }

    [Fact]
    public void AGuildMayHoldSeveralContacts_OnePerDistrict_AndEachGuildHasItsOwn()
    {
        var (w, p) = World();
        foreach (var d in new[] { "docks", "north_gate", "marina" }) Assert.True(w.Contacts.MakeContact(p, d, new Random(3)).Created);
        Assert.Equal(new[] { "docks", "north_gate", "marina" }, w.Contacts.ContactsOf(p).Select(c => c.DistrictId));
        Assert.True(w.Contacts.MakeContact("a", "docks", new Random(3)).Created);   // another guild may know the same district
        Assert.Equal(3, w.Contacts.ContactsOf(p).Count);
        Assert.Single(w.Contacts.ContactsOf("a"));
        Assert.True(w.Contacts.HasContact(p, "marina"));
        Assert.False(w.Contacts.HasContact("a", "marina"));
        Assert.All(w.Contacts.ContactsOf(p).Concat(w.Contacts.ContactsOf("a")), c => Assert.Equal(c.GuildId + "_contact_" + c.DistrictId, c.Id));
    }

    [Fact]
    public void ADistrictWithNoStockHasNoSupplier_AndAnUnknownGuildThrows()
    {
        var (w, p) = World();
        var r = w.Contacts.MakeContact(p, "market", new Random(1));
        Assert.Equal(ContactOutcome.NoSupplier, r.Outcome);
        Assert.Equal("No supplier here", r.Text);
        Assert.Empty(w.Contacts.ContactsOf(p));
        Assert.Throws<ArgumentException>(() => w.Contacts.MakeContact("nobody", "docks", new Random(1)));
    }

    [Fact]
    public void TheSameSeedGivesTheSameContact_AndAcrossSeedsBothOneAndTwoKindsAppear()
    {
        var kinds = new HashSet<int>();
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 200; seed++)
        {
            var (w, p) = World();
            var a = w.Contacts.MakeContact(p, "north_gate", new Random(seed)).Contact!;
            var (w2, p2) = World();
            var b = w2.Contacts.MakeContact(p2, "north_gate", new Random(seed)).Contact!;
            Assert.Equal(a.ItemKinds, b.ItemKinds);
            kinds.Add(a.ItemKinds.Count);
            foreach (var k in a.ItemKinds) seen.Add(k);
        }
        Assert.Equal(new[] { 1, 2 }, kinds.OrderBy(x => x));
        Assert.Equal(DistrictStock.Default.For("north_gate").OrderBy(x => x), seen.OrderBy(x => x));   // every stocked item can be drawn
    }

    [Fact]
    public void AStockListOfOneItem_GivesExactlyThatKind()
    {
        var (w, p) = World();
        var cs = new SupplierContacts(w, new DistrictStock(new Dictionary<string, IReadOnlyList<string>> { ["docks"] = new[] { "poppy_tar" } }));
        Assert.Equal(new[] { "poppy_tar" }, cs.MakeContact(p, "docks", new Random(5)).Contact!.ItemKinds);
        Assert.Equal(new[] { "poppy_tar" }, cs.DealingIn(p, "poppy_tar").Single().ItemKinds);
        Assert.Empty(cs.DealingIn(p, "fine_silks"));
    }
}
