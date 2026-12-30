using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Holdings tab: the Headquarters (owner 2026-12-29: "a single holding ... called your headquarters") plus every Storehouse and
/// Safehouse the player has established (owner 2026-12-30), each row with a small icon per kind, the name, a kind tag and the
/// district name. The headquarters row is not tappable. Tapping a Storehouse opens its inventory view with a Back button and the line
/// "No inventory system yet" (items do not exist; chosen, owner may change); tapping a Safehouse shows a short info card that says
/// what it does (a safer outcome when a mission fails). Read from the world; no rules live here.
/// </summary>
public partial class HoldingsScreen : ListScreen
{
    public const string NoInventoryText = "No inventory system yet";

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
    }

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
            box.AddChild(new Label { Name = "InventoryHeading", Text = "Inventory", ThemeTypeVariation = "HintLabel" });
            box.AddChild(new Label { Name = "NoInventoryLabel", Text = NoInventoryText, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }
        else
        {
            box.AddChild(new Label { Name = "SafehouseEffectLabel", Text = SafehouseText, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }
        card.AddChild(ListWidgets.Padded(box));
        List.AddChild(card);
    }
}
