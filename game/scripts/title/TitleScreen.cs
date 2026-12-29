using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Title;

/// <summary>
/// Title screen shown at launch: "Underhanded Empire" engraved in stone, New Game (enters the map
/// view, res://scenes/main.tscn) and Continue Game (does nothing yet: it looks disabled but is
/// still pressable; chosen, owner may change). The only way back to the title is OK on the game-over popover
/// (see <see cref="AdventurersGuild.Main"/>); New Game then starts a fresh game.
/// Procedural look only: theme styleboxes and generated grain, no art.
/// </summary>
public partial class TitleScreen : Control
{
    public const string GameTitle = "Underhanded Empire";
    public const string MainScene = "res://scenes/main.tscn";
    public const string Scene = "res://scenes/title.tscn";

    /// <summary>Raised when Continue Game is pressed. Nothing listens; there is no save to continue.</summary>
    [Signal] public delegate void ContinuePressedEventHandler();

    public override void _Ready()
    {
        Theme = StoneTheme.Build();

        var bg = new ColorRect { Name = "Background", Color = new Color(0.2f, 0.18f, 0.15f), MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var center = new CenterContainer { Name = "Center" };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var column = new VBoxContainer { Name = "Column", CustomMinimumSize = new Vector2(300, 0) };
        column.AddThemeConstantOverride("separation", 14);
        center.AddChild(column);

        // Carved plaque with the engraved title (gold text, dark outline, light lip: HeadingLabel).
        var plaque = new PanelContainer { Name = "Plaque" };
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_top", 22);
        margin.AddThemeConstantOverride("margin_bottom", 22);
        var title = new Label
        {
            Name = "TitleLabel",
            Text = GameTitle,
            ThemeTypeVariation = "HeadingLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Word,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        title.AddThemeFontSizeOverride("font_size", 46);
        title.AddThemeConstantOverride("outline_size", 4);
        title.AddThemeConstantOverride("shadow_offset_y", 2);
        margin.AddChild(title);
        plaque.AddChild(margin);
        column.AddChild(plaque);

        column.AddChild(new Control { Name = "Gap", CustomMinimumSize = new Vector2(0, 18), MouseFilter = MouseFilterEnum.Ignore });

        var newGame = MakeButton("NewGameButton", "New Game");
        newGame.Pressed += OnNewGame;
        column.AddChild(newGame);

        var cont = MakeButton("ContinueButton", "Continue Game");
        cont.Modulate = new Color(1, 1, 1, 0.45f);   // looks disabled, still pressable, no effect
        cont.Pressed += () => EmitSignal(SignalName.ContinuePressed);
        column.AddChild(cont);

        AddChild(StoneTheme.CreateGrainOverlay());
    }

    static Button MakeButton(string name, string text)
    {
        var b = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 56) };
        b.AddThemeFontSizeOverride("font_size", 20);
        return b;
    }

    /// <summary>New Game: draws a fresh seed from the system clock; the main scene builds the world from it (docs/features/new-game.md).</summary>
    void OnNewGame()
    {
        AdventurersGuild.Mock.MockData.PendingSeed = AdventurersGuild.Mock.MockData.FreshSeed();
        GetTree().ChangeSceneToFile(MainScene);
    }
}
