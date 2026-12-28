using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild;

/// <summary>
/// Root of the UI shell: thin status bar on top, switchable content area, bottom tab bar.
/// Values shown in the status bar come from <see cref="MockData"/> (MOCK) until game state exists.
/// </summary>
public partial class Main : Control
{
    Control[] _screens = System.Array.Empty<Control>();

    public override void _Ready()
    {
        Theme = StoneTheme.Build();

        _screens = new[]
        {
            GetNode<Control>("%MapScreen"),
            GetNode<Control>("%GuildScreen"),
            GetNode<Control>("%HiresScreen"),
            GetNode<Control>("%HoldingsScreen"),
        };
        var tabs = new[]
        {
            GetNode<Button>("%MapTab"),
            GetNode<Button>("%GuildTab"),
            GetNode<Button>("%HiresTab"),
            GetNode<Button>("%HoldingsTab"),
        };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].Toggled += on => { if (on) ShowScreen(index); };
        }
        ShowScreen(0);

        ShowMockStatus();

        // Grain goes last so it sits over every surface; it ignores input.
        AddChild(StoneTheme.CreateGrainOverlay());

        ApplySafeArea();
        GetViewport().SizeChanged += ApplySafeArea;
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= ApplySafeArea;
    }

    /// <summary>Shows exactly one of Map, Guild, Hires, Holdings (0..3).</summary>
    public void ShowScreen(int index)
    {
        for (int i = 0; i < _screens.Length; i++)
            _screens[i].Visible = i == index;
    }

    void ShowMockStatus()
    {
        GetNode<Label>("%GoldLabel").Text = $"GOLD {MockData.Gold:N0}";
        GetNode<Label>("%WagesLabel").Text = $"(-{MockData.WagesDue:N0} due)";
        GetNode<Label>("%MonthLabel").Text = $"MONTH {MockData.Month}";

        var pips = GetNode<HBoxContainer>("%Pips");
        for (int i = 0; i < MockData.InfamyPipCount; i++)
        {
            var pip = new Panel
            {
                Name = $"Pip{i}",
                CustomMinimumSize = new Vector2(8, 14),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            pip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = i < MockData.InfamyPips ? new Color("d9772f") : StoneTheme.StoneDark,
                BorderColor = new Color("0d0b08"),
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            pips.AddChild(pip);
        }
    }

    /// <summary>Keeps the UI clear of notches and system bars on a phone. No-op on desktop.</summary>
    void ApplySafeArea()
    {
        var safe = GetNode<MarginContainer>("%Safe");
        var insets = SafeAreaInsets.None;
        if (OS.HasFeature("android") || OS.HasFeature("ios"))
        {
            var screen = DisplayServer.ScreenGetSize();
            var area = DisplayServer.GetDisplaySafeArea();
            var view = GetViewportRect().Size;
            insets = SafeAreaInsets.Compute(
                screen.X, screen.Y, area.Position.X, area.Position.Y, area.Size.X, area.Size.Y,
                view.X, view.Y);
        }
        safe.AddThemeConstantOverride("margin_left", Mathf.CeilToInt(insets.Left));
        safe.AddThemeConstantOverride("margin_top", Mathf.CeilToInt(insets.Top));
        safe.AddThemeConstantOverride("margin_right", Mathf.CeilToInt(insets.Right));
        safe.AddThemeConstantOverride("margin_bottom", Mathf.CeilToInt(insets.Bottom));
    }
}
