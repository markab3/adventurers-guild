using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Holdings tab: the player's holdings (owner 2026-12-29: "a single holding ... called your headquarters"). At the start the
/// only holding is the Headquarters, in the player's starting district (read from the world). Storehouses and their
/// inventories are not built; the owner said they can come later. The headquarters row is not tappable.
/// </summary>
public partial class HoldingsScreen : ListScreen
{
    protected override string HeadingText => "Holdings";

    protected override void Rebuild()
    {
        Clear();
        Title.Text = "Holdings";
        var world = MissionPlay.World;
        var holdings = world.Player.Holdings;
        Aside.Text = holdings.Count == 1 ? "1 holding" : $"{holdings.Count} holdings";
        foreach (var h in holdings)
        {
            var row = new Button
            {
                Name = "Building_" + h.Id,
                CustomMinimumSize = new Vector2(0, 64),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Disabled = true,
                FocusMode = FocusModeEnum.None,
            };
            row.SetMeta("building", h.Id);
            row.SetMeta("drill_down", false);
            // A disabled Button would dim everything; the row is shown at full strength but ignores taps.
            row.AddThemeStyleboxOverride("disabled", StoneTheme.Raised(StoneTheme.Stone, 8));

            var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
            content.SetAnchorsPreset(LayoutPreset.FullRect);
            content.OffsetLeft = 8; content.OffsetRight = -10; content.OffsetTop = 6; content.OffsetBottom = -6;
            content.AddThemeConstantOverride("separation", 10);

            content.AddChild(Glyph("H"));
            var info = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 6);
            line.AddChild(new Label { Name = "NameLabel", Text = h.Name, ThemeTypeVariation = "HeadingLabel", MouseFilter = MouseFilterEnum.Ignore });
            line.AddChild(ListWidgets.Tag(h.Kind));
            info.AddChild(line);
            info.AddChild(new Label
            {
                Name = "DetailLabel",
                Text = world.Map.Find(h.DistrictId)?.Name ?? h.DistrictId,
                ThemeTypeVariation = "HintLabel",
                MouseFilter = MouseFilterEnum.Ignore,
            });
            content.AddChild(info);
            row.AddChild(content);
            List.AddChild(row);
        }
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
