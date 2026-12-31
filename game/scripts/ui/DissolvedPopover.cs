using Godot;

namespace AdventurersGuild.Ui;

/// <summary>
/// The game-over popover (owner statement 2026-12-29, docs/features/victory-and-rivals.md): a modal stone panel centred over
/// everything, behind it a dark scrim that stops every touch, with the owner's sentence and one OK button. OK raises
/// <see cref="Confirmed"/>; the owner of the popover then returns to the title screen. Look and size are chosen, owner may
/// change; not tested on a device.
/// </summary>
public partial class DissolvedPopover : Control
{
    /// <summary>The owner's sentence, exactly.</summary>
    public const string Message = "You no longer have any more characters and your guild is dissolved.";

    /// <summary>Chosen text (owner may change) for the second loss cause, no holdings (docs/features/victory-and-rivals.md); parallel to the owner's wording.</summary>
    public const string NoHoldingsMessage = "You no longer have any holdings and your guild is dissolved.";

    /// <summary>Chosen text (the owner gave none) when every rival guild has fallen; shown by the victory popover (same panel, node name <see cref="VictoryName"/>).</summary>
    public const string VictoryMessage = "Every rival guild has fallen. Tor-Caelis is yours.";

    /// <summary>Node name of the no-characters popover (the default).</summary>
    public const string DissolvedName = "DissolvedPopover";
    /// <summary>Node name of the no-holdings popover (chosen).</summary>
    public const string NoHoldingsName = "NoHoldingsPopover";
    /// <summary>Node name of the victory popover (chosen).</summary>
    public const string VictoryName = "VictoryPopover";

    /// <summary>The text shown; set before the popover enters the tree. Defaults to the owner's no-characters sentence.</summary>
    public string Text { get; set; } = Message;

    /// <summary>The node name, which tells the three game-over popovers apart (same stone panel, scrim and one OK button); set before it enters the tree.</summary>
    public string PopoverName { get; set; } = DissolvedName;

    /// <summary>Raised when OK is pressed.</summary>
    public event System.Action? Confirmed;

    public override void _Ready()
    {
        Name = PopoverName;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        var scrim = new ColorRect { Name = "Scrim", Color = new Color(0f, 0f, 0f, 0.72f), MouseFilter = MouseFilterEnum.Stop };
        scrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(scrim);

        var center = new CenterContainer { Name = "Center", MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { Name = "Panel", CustomMinimumSize = new Vector2(290, 0) };
        center.AddChild(panel);
        var pad = new MarginContainer();
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            pad.AddThemeConstantOverride("margin_" + side, 16);
        panel.AddChild(pad);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 16);
        pad.AddChild(box);

        var label = new Label
        {
            Name = "MessageLabel",
            Text = Text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(250, 0),
            ThemeTypeVariation = "HeadingLabel",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 20);
        box.AddChild(label);

        var ok = new Button { Name = "OkButton", Text = "OK", CustomMinimumSize = new Vector2(0, 56) };
        ok.AddThemeFontSizeOverride("font_size", 20);
        ok.Pressed += () => Confirmed?.Invoke();
        box.AddChild(ok);
        ok.GrabFocus();
    }
}
