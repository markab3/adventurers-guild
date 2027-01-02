using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Holdings tab: the Headquarters (owner 2026-12-29: "a single holding ... called your headquarters") plus every Storehouse and
/// Safehouse the player has established (owner 2026-12-30), each row with a small icon per kind, the name, a kind tag and the
/// district name. The headquarters row is not tappable. Tapping a Storehouse opens its inventory view with a Back button, the capacity
/// line ("12 of 40") and the items (name, kind, quantity, value; chosen, owner may change); tapping a Safehouse shows a short info card
/// that says what it does (a safer outcome when a mission fails). A "Contacts" section at the bottom of the list shows the guild's supplier
/// contacts (district, item kinds). Read from the world; no rules live here.
/// </summary>
public partial class HoldingsScreen : ListScreen
{
    /// <summary>Shown in a Storehouse with no items.</summary>
    public const string EmptyInventoryText = "Empty";
    /// <summary>Shown under "Contacts" while the guild has none.</summary>
    public const string NoContactsText = "No supplier contacts yet";

    /// <summary>The capacity line of a Storehouse: item units held "of" what it can hold.</summary>
    public static string CapacityText(int used, int capacity) => $"{used} of {capacity}";

    /// <summary>"Adds 20 to the failure score of missions in this district", with the meaning in the owner's terms.</summary>
    public static string SafehouseText => $"Adds {MissionRunner.SafehouseScoreBonus} to the failure score of missions in this district: a safer outcome when a mission fails.";

    protected override string HeadingText => "Holdings";

    Holding? _detail;

    /// <summary>The holding whose inventory or info is open, or null for the list.</summary>
    public string? OpenHoldingId => _detail?.Id;

    protected override void Rebuild()
    {
        _detail = null;   // the list is the home view each time the tab is shown
        Refresh();
    }

    /// <summary>Opens a holding by id as a tap on its row does (also for tests); false for the headquarters or an unknown id.</summary>
    public bool OpenHolding(string id)
    {
        var h = MissionPlay.World.Player.Holdings.FirstOrDefault(x => x.Id == id);
        if (h == null || h.Kind == Holding.HeadquartersKind) return false;
        _detail = h;
        Refresh();
        return true;
    }

    /// <summary>Back from an inventory or info view to the list.</summary>
    public void CloseHolding()
    {
        _detail = null;
        Refresh();
    }

    void Refresh()
    {
        Clear();
        var world = MissionPlay.World;
        if (_detail is { } open && world.Player.Holdings.Contains(open))
        {
            ShowDetail(open, world.Map.Find(open.DistrictId)?.Name ?? open.DistrictId);
            return;
        }
        _detail = null;
        Title.Text = "Holdings";
        var holdings = world.Player.Holdings;
        Aside.Text = holdings.Count == 1 ? "1 holding" : $"{holdings.Count} holdings";
        foreach (var h in holdings)
            List.AddChild(MakeRow(h, world.Map.Find(h.DistrictId)?.Name ?? h.DistrictId));
        AddContacts(world);
        // ---- DEBUG-ONLY (REMOVE when missions produce items and contacts, the next card) ----
        // Adds a test item and a supplier contact so the Storehouse and Contacts views can be tried on a phone. Debug builds only
        // (OS.IsDebugBuild); never shown in a release export.
        if (OS.IsDebugBuild()) List.AddChild(MakeDebugControl());
        // ---- END DEBUG-ONLY ----
    }

    void AddContacts(WorldState world)
    {
        var section = new VBoxContainer { Name = "Contacts", MouseFilter = MouseFilterEnum.Ignore };
        section.AddThemeConstantOverride("separation", 6);
        var contacts = world.Contacts.ContactsOf(world.Player.Id);
        section.AddChild(new Label { Name = "ContactsHeading", Text = "Contacts", ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
        if (contacts.Count == 0)
            section.AddChild(new Label { Name = "NoContactsLabel", Text = NoContactsText, ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        foreach (var c in contacts)
        {
            var kinds = string.Join(", ", c.ItemKinds.Select(id => world.Inventory.Catalogue.Find(id)?.Name ?? id));
            var card = new PanelContainer { Name = "Contact_" + c.Id, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            box.AddChild(new Label { Name = "NameLabel", Text = world.Map.Find(c.DistrictId)?.Name ?? c.DistrictId, ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
            box.AddChild(new Label { Name = "DetailLabel", Text = kinds, ThemeTypeVariation = "HintLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore });
            card.AddChild(ListWidgets.Padded(box));
            section.AddChild(card);
        }
        List.AddChild(section);
    }

    // ---- DEBUG-ONLY (REMOVE with the control above) ----
    Control MakeDebugControl()
    {
        var box = new VBoxContainer { Name = "DebugItems", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(new Label { Name = "DebugLabel", Text = "DEBUG: items and contacts", ThemeTypeVariation = "StatusWarnLabel", MouseFilter = MouseFilterEnum.Ignore });
        var item = new Button { Name = "DebugAddItem", Text = "Add a test item", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        item.Pressed += () => { _debugMessage = DebugAddItem(); Refresh(); };
        var contact = new Button { Name = "DebugAddContact", Text = "Add a supplier contact", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        contact.Pressed += () => { _debugMessage = DebugAddContact(); Refresh(); };
        box.AddChild(item);
        box.AddChild(contact);
        box.AddChild(new Label { Name = "DebugResult", Text = _debugMessage, ThemeTypeVariation = "HintLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore });
        return box;
    }

    string _debugMessage = "";
    int _debugItemCount;

    /// <summary>DEBUG-ONLY (REMOVE): adds 1 to 5 of the next catalogue item (in turn) to the player's Storehouses; returns the message shown.</summary>
    public string DebugAddItem()
    {
        var world = MissionPlay.World;
        var items = world.Inventory.Catalogue.Items;
        var def = items[_debugItemCount % items.Count];
        int qty = 1 + _debugItemCount % 5;
        var r = world.Inventory.Add(world.Player.Id, def.Id, qty);
        if (r.Stored) _debugItemCount++;   // a refused add is tried again with the same item
        return r.Stored ? $"Added {qty} x {def.Name}" : StorehouseInventory.NoSpaceText;
    }

    /// <summary>DEBUG-ONLY (REMOVE): makes a supplier contact in the first stocked district the player has none in (random item kinds); returns the message shown.</summary>
    public string DebugAddContact()
    {
        var world = MissionPlay.World;
        string? district = world.Contacts.Stock.DistrictIds.FirstOrDefault(d => !world.Contacts.HasContact(world.Player.Id, d));
        if (district == null) return SupplierContacts.AlreadyKnownText;
        var r = world.Contacts.MakeContact(world.Player.Id, district, new System.Random(world.Seed + world.Contacts.ContactsOf(world.Player.Id).Count));
        return $"{r.Text}: {world.Map.Find(district)?.Name ?? district}";
    }
    // ---- END DEBUG-ONLY ----

    Button MakeRow(Holding h, string districtName)
    {
        bool tappable = h.Kind != Holding.HeadquartersKind;
        var row = new Button
        {
            Name = "Building_" + h.Id,
            CustomMinimumSize = new Vector2(0, 64),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Disabled = !tappable,
            FocusMode = tappable ? FocusModeEnum.All : FocusModeEnum.None,
        };
        row.SetMeta("building", h.Id);
        row.SetMeta("kind", h.Kind);
        row.SetMeta("drill_down", tappable);
        // A disabled Button would dim everything; the headquarters row is shown at full strength but ignores taps.
        row.AddThemeStyleboxOverride("disabled", StoneTheme.Raised(StoneTheme.Stone, 8));
        if (tappable)
        {
            var id = h.Id;
            row.Pressed += () => OpenHolding(id);
        }

        var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
        content.SetAnchorsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = 8; content.OffsetRight = -10; content.OffsetTop = 6; content.OffsetBottom = -6;
        content.AddThemeConstantOverride("separation", 10);

        content.AddChild(new HoldingIcon { Name = "Icon", Kind = h.Kind });
        var info = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(new Label { Name = "NameLabel", Text = h.Name, ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
        line.AddChild(ListWidgets.Tag(h.Kind));
        info.AddChild(line);
        info.AddChild(new Label { Name = "DetailLabel", Text = districtName, ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        content.AddChild(info);
        row.AddChild(content);
        return row;
    }

    void ShowDetail(Holding h, string districtName)
    {
        Title.Text = h.Kind;
        Aside.Text = districtName;

        var back = new Button { Name = "BackButton", Text = "Back", CustomMinimumSize = new Vector2(0, 56), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        back.Pressed += CloseHolding;
        List.AddChild(back);

        var card = new PanelContainer { Name = h.Kind == Holding.StorehouseKind ? "InventoryView" : "SafehouseInfo", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 10);
        head.AddChild(new HoldingIcon { Name = "Icon", Kind = h.Kind });
        var names = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        names.AddChild(new Label { Name = "NameLabel", Text = h.Name, ThemeTypeVariation = "HeadingLabel" });
        names.AddChild(new Label { Name = "DetailLabel", Text = districtName, ThemeTypeVariation = "HintLabel" });
        head.AddChild(names);
        box.AddChild(head);
        box.AddChild(new HSeparator());
        if (h.Kind == Holding.StorehouseKind)
        {
            var world = MissionPlay.World;
            var inv = world.Inventory;
            string guildId = world.Player.Id;
            var heading = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            heading.AddChild(new Label { Name = "InventoryHeading", Text = "Inventory", ThemeTypeVariation = "HintLabel", SizeFlagsHorizontal = SizeFlags.ExpandFill });
            heading.AddChild(new Label { Name = "CapacityLabel", Text = CapacityText(inv.Used(guildId, h.Id), inv.Capacity), ThemeTypeVariation = "HeadingLabel" });
            box.AddChild(heading);
            var items = inv.ItemsIn(guildId, h.Id);
            if (items.Count == 0)
                box.AddChild(new Label { Name = "EmptyInventoryLabel", Text = EmptyInventoryText, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            foreach (var e in items) box.AddChild(MakeItemRow(inv.Catalogue.Find(e.ItemId), e));
        }
        else
        {
            box.AddChild(new Label { Name = "SafehouseEffectLabel", Text = SafehouseText, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }
        card.AddChild(ListWidgets.Padded(box));
        List.AddChild(card);
    }

    /// <summary>One stack: name, kind tag, "N gold each", quantity and the stack's value (quantity x base value).</summary>
    static Control MakeItemRow(ItemDef? def, InventoryEntry e)
    {
        var row = new HBoxContainer { Name = "Item_" + e.ItemId, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        var names = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(new Label { Name = "NameLabel", Text = def?.Name ?? e.ItemId, ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
        line.AddChild(ListWidgets.Tag(def?.Kind.ToString() ?? "?"));
        names.AddChild(line);
        int each = def?.Value ?? 0;
        names.AddChild(new Label { Name = "EachLabel", Text = $"{each} gold each", ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        row.AddChild(names);
        row.AddChild(new Label { Name = "QuantityLabel", Text = $"x{e.Quantity}", MouseFilter = MouseFilterEnum.Ignore });
        row.AddChild(new Label { Name = "ValueLabel", Text = $"{each * e.Quantity} gold", ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        return row;
    }
}
