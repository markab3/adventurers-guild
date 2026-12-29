using System.Linq;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Guild tab: a plain scrolling list of all characters (owner: "a screen that just lists out all your characters").
/// Each row shows portrait, name, role, status, monthly wage, the six ability scores and skills as chips.
/// No detail screen (the owner asked for a list only). Data is the MOCK roster; the list is rebuilt whenever the
/// tab is shown, so hired and sent characters appear.
/// </summary>
public partial class GuildScreen : ListScreen
{
    protected override string HeadingText => "Your Guild";

    protected override void Rebuild()
    {
        Clear();
        var chars = MockData.Characters;
        Aside.Text = $"{chars.Count} agents, {chars.Sum(c => c.MonthlyWage)} gold per month";
        foreach (var c in chars)
            List.AddChild(MakeRow(c));
    }

    static string StatusOf(MockData.Character c) =>
        c.IsAway ? (string.IsNullOrWhiteSpace(c.AwayDetail) ? "Away" : $"Away: {c.AwayDetail}")
        : c.IsInjured ? (string.IsNullOrWhiteSpace(c.InjuryDetail) ? "Injured" : $"Injured, {c.InjuryDetail}")
        : "Idle";

    static Control MakeRow(MockData.Character c)
    {
        var card = ListWidgets.Card("Row_" + c.Id);
        var hbox = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 10);
        card.AddChild(ListWidgets.Padded(hbox));

        hbox.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId, SizeFlagsVertical = SizeFlags.ShrinkBegin });

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 3);
        hbox.AddChild(col);

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddChild(new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        top.AddChild(new Label { Name = "WageLabel", Text = $"{c.MonthlyWage}g/mo", ThemeTypeVariation = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(top);

        col.AddChild(new Label { Name = "RoleStatusLabel", Text = $"{c.Role} \u00b7 {StatusOf(c)}", ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(ListWidgets.StatGrid(c.Scores));
        col.AddChild(ListWidgets.SkillChips(c.Skills));
        return card;
    }
}
