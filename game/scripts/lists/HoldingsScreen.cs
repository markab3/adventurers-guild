using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Holdings tab: a list of buildings (headquarters, storehouses) with drill down into a storehouse's inventory
/// (owner: "a screen listing your holdings (buildings) with drill down into storehouses for inventory").
/// A Back button returns to the list. Buildings, slot counts and items are MOCK. The headquarters is not
/// tappable (the owner stated drill down for storehouses only).
/// </summary>
public partial class HoldingsScreen : ListScreen
{
    MockData.Building? _open;

    protected override string HeadingText => "Holdings";

    protected override void Rebuild()
    {
        Clear();
        if (_open == null) ShowBuildings(); else ShowInventory(_open);
    }

    void ShowBuildings()
    {
        Title.Text = "Holdings";
        Aside.Text = $"{MockData.Buildings.Count} buildings";
        foreach (var b in MockData.Buildings)
        {
            var building = b;
            bool storehouse = b.Kind == "Storehouse";
            var row = new Button
            {
                Name = "Building_" + b.Id,
                CustomMinimumSize = new Vector2(0, 64),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Disabled = !storehouse,
                FocusMode = FocusModeEnum.None,
            };
            row.SetMeta("building", b.Id);
            row.SetMeta("drill_down", storehouse);
            // A disabled Button would dim everything; the headquarters row is shown at full strength but ignores taps.
            if (!storehouse)
            {
                row.AddThemeStyleboxOverride("disabled", StoneTheme.Raised(StoneTheme.Stone, 8));
            }

            var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
            content.SetAnchorsPreset(LayoutPreset.FullRect);
            content.OffsetLeft = 8; content.OffsetRight = -10; content.OffsetTop = 6; content.OffsetBottom = -6;
            content.AddThemeConstantOverride("separation", 10);

            content.AddChild(Glyph(b.Kind == "Headquarters" ? "H" : "S"));
            var info = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 6);
            line.AddChild(new Label { Name = "NameLabel", Text = b.Name, ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
            line.AddChild(ListWidgets.Tag(storehouse ? b.District : b.Kind));
            info.AddChild(line);
            info.AddChild(new Label
            {
                Name = "DetailLabel",
                Text = storehouse ? $"{b.SlotsUsed} of {b.SlotsTotal} slots used" : b.District,
                ThemeTypeVariation = "HintLabel",
                MouseFilter = MouseFilterEnum.Ignore,
            });
            content.AddChild(info);
            if (storehouse)
                content.AddChild(new Label { Text = ">", ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
            row.AddChild(content);
            row.Pressed += () => { _open = building; Rebuild(); };
            List.AddChild(row);
        }
        List.AddChild(new Label
        {
            Name = "Footnote",
            Text = "Tap a storehouse to see its inventory.",
            ThemeTypeVariation = "HintLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    void ShowInventory(MockData.Building b)
    {
        Title.Text = $"Storehouse: {b.District}";
        Aside.Text = "";
        var back = new Button
        {
            Name = "BackButton",
            Text = "Back",
            CustomMinimumSize = new Vector2(96, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
        };
        back.Pressed += () => { _open = null; Rebuild(); };
        List.AddChild(back);
        List.AddChild(ListWidgets.Hint($"{b.SlotsUsed} of {b.SlotsTotal} slots used", "SlotsLabel"));

        var items = new VBoxContainer { Name = "Inventory", SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        items.AddThemeConstantOverride("separation", 6);
        foreach (var item in b.Items)
        {
            var card = ListWidgets.Card("Item_" + item.Name);
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 10);
            row.AddChild(Glyph(item.Name[..1].ToUpperInvariant()));
            row.AddChild(new Label { Name = "NameLabel", Text = item.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            row.AddChild(new Label { Name = "CountLabel", Text = $"x{item.Count}", ThemeTypeVariation = "StatusLabel", SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            card.AddChild(ListWidgets.Padded(row));
            items.AddChild(card);
        }
        if (b.Items.Count == 0)
            items.AddChild(ListWidgets.Hint("Empty.", "EmptyLabel"));
        List.AddChild(items);
    }

    /// <summary>Placeholder square with a letter, standing in for an icon (no art exists).</summary>
    static Control Glyph(string letter)
    {
        var p = new PanelContainer { Name = "Glyph", CustomMinimumSize = new Vector2(36, 36), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.07f, 0.06f),
            BorderColor = new Color("0d0b08"),
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        });
        p.AddChild(new Label
        {
            Text = letter,
            ThemeTypeVariation = "HeadingLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        return p;
    }
}
