using Godot;

namespace AdventurersGuild.Ui;

/// <summary>
/// Builds the stone Theme resource in code from procedural parts only (StyleBoxFlat borders and
/// shadows, a generated noise texture). No imported art, no copied game art, default font.
/// Colours are look-and-feel choices (chosen, owner may change), not game data.
/// Type variations: HeadingLabel, StatusLabel, StatusWarnLabel, HintLabel,
/// StatusBarPanel, TabBarPanel, TabButton. Plain Panel, PanelContainer and Button are stone too.
/// </summary>
public static class StoneTheme
{
    /// <summary>Minimum height of anything the player taps, in viewport pixels.</summary>
    public const int MinTouchHeight = 44;

    public static readonly Color Stone = new("6d665a");
    public static readonly Color StoneLight = new("8f8778");
    public static readonly Color StoneDark = new("3b362e");
    public static readonly Color Void = new("14110d");
    public static readonly Color Gold = new("d2ad55");
    public static readonly Color GoldDark = new("8a6d2b");
    public static readonly Color Parchment = new("d9cdb0");
    public static readonly Color Warn = new("e29a8f");
    /// <summary>Text on a greyed (disabled) row: quieter than Parchment, still at least 4.5:1 on StoneDark.</summary>
    public static readonly Color DimText = new("b3a98f");
    static readonly Color Edge = new("0d0b08");

    public static Theme Build()
    {
        var theme = new Theme();

        // Plain panels: raised carved stone with a dark outline and a drop shadow.
        var raised = Raised(Stone);
        theme.SetStylebox("panel", "Panel", raised);
        theme.SetStylebox("panel", "PanelContainer", raised);

        // Labels.
        theme.SetColor("font_color", "Label", Parchment);
        theme.SetConstant("line_spacing", "Label", 2);
        theme.SetFontSize("font_size", "Label", 15);

        // Engraved gold heading: gold text, dark outline above-left, light lip below.
        theme.SetTypeVariation("HeadingLabel", "Label");
        theme.SetColor("font_color", "HeadingLabel", Gold);
        theme.SetColor("font_shadow_color", "HeadingLabel", new Color(1, 1, 1, 0.22f));
        theme.SetConstant("shadow_offset_x", "HeadingLabel", 0);
        theme.SetConstant("shadow_offset_y", "HeadingLabel", 1);
        theme.SetColor("font_outline_color", "HeadingLabel", Edge);
        theme.SetConstant("outline_size", "HeadingLabel", 2);
        theme.SetFontSize("font_size", "HeadingLabel", 20);

        theme.SetTypeVariation("StatusLabel", "Label");
        theme.SetColor("font_color", "StatusLabel", Gold);
        theme.SetColor("font_outline_color", "StatusLabel", Edge);
        theme.SetConstant("outline_size", "StatusLabel", 1);
        theme.SetFontSize("font_size", "StatusLabel", 13);

        theme.SetTypeVariation("StatusWarnLabel", "Label");
        theme.SetColor("font_color", "StatusWarnLabel", Warn);
        theme.SetFontSize("font_size", "StatusWarnLabel", 12);

        theme.SetTypeVariation("HintLabel", "Label");
        theme.SetColor("font_color", "HintLabel", new Color(Parchment, 0.6f));
        theme.SetFontSize("font_size", "HintLabel", 11);

        // Flavor text of a district (owner's in-world description): italic, muted stone-parchment, wrapped by the label.
        // Italic is a slanted copy of the default font (no external font file). Look is chosen, owner may change.
        theme.SetTypeVariation("FlavorLabel", "Label");
        theme.SetColor("font_color", "FlavorLabel", new Color("b9ad92"));
        theme.SetFontSize("font_size", "FlavorLabel", 13);
        theme.SetFont("font", "FlavorLabel", new FontVariation
        {
            BaseFont = ThemeDB.FallbackFont,
            VariationTransform = new Transform2D(new Vector2(1, 0), new Vector2(0.2f, 1), Vector2.Zero),
        });

        // Status bar and tab bar: flat stone strips with a dark seam.
        theme.SetTypeVariation("StatusBarPanel", "PanelContainer");
        theme.SetStylebox("panel", "StatusBarPanel", Strip(bottomSeam: true));
        theme.SetTypeVariation("TabBarPanel", "PanelContainer");
        theme.SetStylebox("panel", "TabBarPanel", Strip(bottomSeam: false));

        // Buttons: carved stone; pressed in when pressed (or toggled on, for tabs).
        ApplyButton(theme, "Button");
        theme.SetTypeVariation("TabButton", "Button");
        ApplyButton(theme, "TabButton");

        theme.SetStylebox("separator", "VSeparator", new StyleBoxFlat
        {
            BgColor = Edge,
            ContentMarginLeft = 2,
            ContentMarginRight = 2,
        });
        theme.SetConstant("separation", "VSeparator", 2);
        return theme;
    }

    static void ApplyButton(Theme theme, string type)
    {
        var pressed = Pressed(StoneDark);
        theme.SetStylebox("normal", type, Raised(Stone, 8));
        theme.SetStylebox("hover", type, Raised(StoneLight, 8));
        theme.SetStylebox("pressed", type, pressed);
        theme.SetStylebox("hover_pressed", type, pressed);
        theme.SetStylebox("disabled", type, Raised(StoneDark, 8));
        theme.SetStylebox("focus", type, new StyleBoxEmpty());
        theme.SetColor("font_color", type, Parchment);
        theme.SetColor("font_hover_color", type, Parchment);
        theme.SetColor("font_pressed_color", type, Gold);
        theme.SetColor("font_hover_pressed_color", type, Gold);
        theme.SetColor("font_disabled_color", type, new Color(Parchment, 0.4f));
        theme.SetColor("font_outline_color", type, Edge);
        theme.SetConstant("outline_size", type, 2);
        theme.SetFontSize("font_size", type, 16);
    }

    /// <summary>Raised stone: light face, dark outline, drop shadow to the lower right.</summary>
    public static StyleBoxFlat Raised(Color face, int margin = 6) => new()
    {
        BgColor = face,
        BorderColor = Edge,
        BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
        CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2,
        ShadowColor = new Color(0, 0, 0, 0.55f),
        ShadowSize = 3,
        ShadowOffset = new Vector2(2, 2),
        ContentMarginLeft = margin, ContentMarginRight = margin,
        ContentMarginTop = margin, ContentMarginBottom = margin,
    };

    /// <summary>Pressed-in stone: darker face, no shadow, content nudged down 1 px.</summary>
    public static StyleBoxFlat Pressed(Color face) => new()
    {
        BgColor = face,
        BorderColor = Edge,
        BorderWidthLeft = 3, BorderWidthTop = 3, BorderWidthRight = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2,
        ContentMarginLeft = 8, ContentMarginRight = 8,
        ContentMarginTop = 9, ContentMarginBottom = 7,
    };

    static StyleBoxFlat Strip(bool bottomSeam) => new()
    {
        BgColor = Stone,
        BorderColor = Edge,
        BorderWidthBottom = bottomSeam ? 2 : 0,
        BorderWidthTop = bottomSeam ? 0 : 2,
        ContentMarginLeft = 8, ContentMarginRight = 8,
        ContentMarginTop = bottomSeam ? 2 : 5, ContentMarginBottom = bottomSeam ? 2 : 5,
    };

    /// <summary>
    /// Tileable grayscale noise with an alpha channel, generated at runtime (no image file).
    /// Laid over the whole UI at low opacity it gives the stone grain.
    /// </summary>
    public static ImageTexture CreateNoiseTexture(int size = 128, int seed = 4)
    {
        var noise = new FastNoiseLite
        {
            NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex,
            Frequency = 0.35f,
            Seed = seed,
            FractalOctaves = 3,
        };
        var img = Image.CreateEmpty(size, size, false, Image.Format.La8);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v = noise.GetNoise2D(x, y) * 0.5f + 0.5f;
                img.SetPixel(x, y, new Color(v, v, v, Mathf.Abs(v - 0.5f) * 2f));
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>Full-rect, input-transparent grain overlay using <see cref="CreateNoiseTexture"/>.</summary>
    public static TextureRect CreateGrainOverlay(float opacity = 0.14f)
    {
        var rect = new TextureRect
        {
            Name = "StoneGrain",
            Texture = CreateNoiseTexture(),
            StretchMode = TextureRect.StretchModeEnum.Tile,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, opacity),
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return rect;
    }
}
