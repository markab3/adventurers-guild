using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Hires tab: this month's candidates. Owner: the list "changes every month - base is 3 randomized candidates
/// with possibly more from areas under your control". The candidates are generated in Core
/// (<c>HireGenerator</c>) and held in MOCK state. Hire moves the candidate into the MOCK roster (no fee is
/// charged: no budget model exists yet).
/// </summary>
public partial class HiresScreen : ListScreen
{
    protected override string HeadingText => "Available Hires";

    protected override void Rebuild()
    {
        Clear();
        Aside.Text = "Refreshes next month";
        foreach (var h in MockData.Hires)
            List.AddChild(MakeRow(h));
        List.AddChild(new Label
        {
            Name = "Footnote",
            Text = MockData.Hires.Count == 0
                ? "No candidates left this month."
                : "Three candidates each month, plus more from territory you control.",
            ThemeTypeVariation = "HintLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    Control MakeRow(MockData.MockHire h)
    {
        var c = h.Candidate;
        var card = ListWidgets.Card("Hire_" + h.Id);
        var hbox = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 10);
        card.AddChild(ListWidgets.Padded(hbox));

        hbox.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId, SizeFlagsVertical = SizeFlags.ShrinkBegin });

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 3);
        hbox.AddChild(col);

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 6);
        top.AddChild(new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        top.AddChild(ListWidgets.Tag(c.Source));
        col.AddChild(top);

        col.AddChild(new Label { Name = "RoleLabel", Text = c.Role, ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(ListWidgets.StatGrid(c.Scores));
        col.AddChild(ListWidgets.SkillChips(c.Skills));

        var bottom = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        bottom.AddChild(new Label { Name = "CostLabel", Text = $"Fee {c.Fee}g \u00b7 {c.Wage}g/month", ThemeTypeVariation = "StatusLabel", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        var hire = new Button { Name = "HireButton", Text = "Hire", CustomMinimumSize = new Vector2(96, StoneTheme.MinTouchHeight) };
        ListWidgets.StyleGold(hire);
        string id = h.Id;
        hire.Pressed += () => OnHire(id);
        bottom.AddChild(hire);
        col.AddChild(bottom);
        return card;
    }

    void OnHire(string id)
    {
        MockData.Hire(id);
        Rebuild();
    }
}
