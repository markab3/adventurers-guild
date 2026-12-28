using System.Collections.Generic;
using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Small pieces shared by the Guild, Hires and Holdings screens. Everything here is display only.
/// Non-interactive nodes ignore the mouse so a touch drag on a row scrolls the list.
/// </summary>
public static class ListWidgets
{
    static StyleBoxFlat Dark(float alpha = 1f) => new()
    {
        BgColor = new Color(0.08f, 0.07f, 0.06f, alpha),
        BorderColor = new Color("0d0b08"),
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 1, ContentMarginBottom = 1,
    };

    /// <summary>One raised stone card (a list row) with a margin; add content to the returned VBox-less panel via <see cref="CardBody"/>.</summary>
    public static PanelContainer Card(string name)
    {
        var card = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
        card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return card;
    }

    /// <summary>Six cells, STR DEX CON INT WIS CHA, each with a small label over the value.</summary>
    public static Control StatGrid(AbilityScores scores)
    {
        var row = new HBoxContainer { Name = "Stats", MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 2);
        foreach (var (label, value) in scores.All)
        {
            var cell = new PanelContainer { Name = "Stat_" + label, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cell.AddThemeStyleboxOverride("panel", Dark());
            var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            box.AddThemeConstantOverride("separation", -2);
            box.AddChild(new Label { Text = label, ThemeTypeVariation = "HintLabel", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore });
            box.AddChild(new Label { Name = "Value", Text = value.ToString(), HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore });
            cell.AddChild(box);
            row.AddChild(cell);
        }
        return row;
    }

    /// <summary>Skills as small chips ("Stealth 2"), wrapping onto more lines when needed.</summary>
    public static Control SkillChips(IReadOnlyDictionary<string, int> skills)
    {
        var flow = new HFlowContainer { Name = "Skills", MouseFilter = Control.MouseFilterEnum.Ignore };
        flow.AddThemeConstantOverride("h_separation", 4);
        flow.AddThemeConstantOverride("v_separation", 4);
        foreach (var (skill, level) in skills)
        {
            var chip = new PanelContainer { Name = "Chip_" + skill, MouseFilter = Control.MouseFilterEnum.Ignore };
            chip.AddThemeStyleboxOverride("panel", Dark());
            chip.AddChild(new Label { Text = $"{skill} {level}", ThemeTypeVariation = "HintLabel", MouseFilter = Control.MouseFilterEnum.Ignore });
            flow.AddChild(chip);
        }
        return flow;
    }

    /// <summary>Small dark tag such as CITY or HEADQUARTERS.</summary>
    public static Control Tag(string text)
    {
        var tag = new PanelContainer { Name = "Tag", MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        tag.AddThemeStyleboxOverride("panel", Dark());
        var label = new Label { Text = text.ToUpperInvariant(), ThemeTypeVariation = "StatusLabel", MouseFilter = Control.MouseFilterEnum.Ignore };
        tag.AddChild(label);
        return tag;
    }

    /// <summary>Margin container with 8 px on every side.</summary>
    public static MarginContainer Padded(Control child, int px = 8)
    {
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            m.AddThemeConstantOverride("margin_" + side, px);
        m.AddChild(child);
        return m;
    }

    public static Label Hint(string text, string name = "") =>
        new() { Name = name, Text = text, ThemeTypeVariation = "HintLabel", MouseFilter = Control.MouseFilterEnum.Ignore };

    public static void StyleGold(Button b)
    {
        b.AddThemeStyleboxOverride("normal", StoneTheme.Raised(StoneTheme.GoldDark, 8));
        b.AddThemeStyleboxOverride("hover", StoneTheme.Raised(StoneTheme.Gold, 8));
        b.AddThemeStyleboxOverride("pressed", StoneTheme.Pressed(new Color("6a5320")));
        b.AddThemeColorOverride("font_color", StoneTheme.Parchment);
    }
}
