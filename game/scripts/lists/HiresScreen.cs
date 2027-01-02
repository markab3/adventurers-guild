using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Hires tab: this month's candidates. Owner: the list "changes every month - base is 3 randomized candidates
/// with possibly more from areas under your control". The candidates are generated in Core
/// (<c>HireGenerator</c>) and held in MOCK state. Hire calls <c>GuildState.TryHire</c>: on success the fee is
/// deducted and the candidate joins the roster; when gold is below the fee the Hire button is disabled with the
/// reason "Not enough gold (need N)" above it, N being the fee (docs/features/guild-finances.md). The header shows
/// the guild's gold.
/// </summary>
public partial class HiresScreen : ListScreen
{
    protected override string HeadingText => "Available Hires";

    public override void _Ready()
    {
        base._Ready();
        MissionPlay.Changed += OnGuildChanged;
    }

    public override void _ExitTree() => MissionPlay.Changed -= OnGuildChanged;

    // Gold changed (hire, reward, month end, debug): refresh affordability and the header while the tab is shown.
    void OnGuildChanged()
    {
        if (!Visible) return;
        int scroll = Scroll.ScrollVertical;
        Rebuild();
        Callable.From(() => Scroll.ScrollVertical = scroll).CallDeferred();   // keep the reading position
    }

    /// <summary>The reason shown over a disabled Hire button (chosen wording, owner may change). N is the fee.</summary>
    public static string NotEnoughGoldText(int fee) => $"Not enough gold (need {fee:N0})";

    protected override void Rebuild()
    {
        Clear();
        Aside.Text = $"Your gold: {MockData.Guild.Gold:N0}";
        foreach (var h in MockData.Hires)
            List.AddChild(MakeRow(h));
        List.AddChild(new Label
        {
            Name = "Footnote",
            Text = MockData.Hires.Count == 0
                ? "No candidates left this month."
                : "Refreshes next month. Three candidates each month, plus more from territory you control.",
            ThemeTypeVariation = "HintLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        // ---- DEBUG-ONLY (REMOVE once real income and costs exist; see docs/features/guild-finances.md) ----
        // Sets the guild's gold to a chosen value so the not-enough-gold paths (greyed Hire, month-end drops) can be
        // tried on a phone. Debug builds only (OS.IsDebugBuild); never shown in a release export.
        if (OS.IsDebugBuild())
        {
            List.AddChild(MakeDebugGoldControl());
            List.AddChild(MakeDebugRosterControl());
        }
        // ---- END DEBUG-ONLY ----
    }

    // ---- DEBUG-ONLY (REMOVE with the control above) ----
    Control MakeDebugGoldControl()
    {
        var box = new VBoxContainer { Name = "DebugGold", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(new Label { Name = "DebugLabel", Text = "DEBUG: set guild gold", ThemeTypeVariation = "StatusWarnLabel", MouseFilter = MouseFilterEnum.Ignore });
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        var input = new LineEdit
        {
            Name = "DebugGoldInput",
            Text = MockData.Guild.Gold.ToString(),
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        var set = new Button { Name = "DebugGoldSet", Text = "Set gold", CustomMinimumSize = new Vector2(96, StoneTheme.MinTouchHeight) };
        set.Pressed += () => { if (int.TryParse(input.Text.Trim(), out int v)) SetGold(v); };
        row.AddChild(input);
        row.AddChild(set);
        box.AddChild(row);
        return box;
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the guild gold to <paramref name="value"/> (0 or more) through the guild's own Pay/AddGold.</summary>
    public static void SetGold(int value)
    {
        value = System.Math.Max(0, value);
        var g = MockData.Guild;
        if (value > g.Gold) g.AddGold(value - g.Gold);
        else if (value < g.Gold) g.Pay(g.Gold - value);
    }

    Control MakeDebugRosterControl()
    {
        var box = new VBoxContainer { Name = "DebugRoster", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(new Label { Name = "DebugRosterLabel", Text = "DEBUG: shrink roster (lose condition)", ThemeTypeVariation = "StatusWarnLabel", MouseFilter = MouseFilterEnum.Ignore });
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        var one = new Button { Name = "DebugRosterOne", Text = "Keep one", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        one.Pressed += () => SetRosterSize(1);
        var none = new Button { Name = "DebugRosterEmpty", Text = "Empty roster", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        none.Pressed += () => SetRosterSize(0);
        row.AddChild(one);
        row.AddChild(none);
        box.AddChild(row);
        return box;
    }

    /// <summary>
    /// DEBUG-ONLY (REMOVE): removes characters (last first) until at most <paramref name="keep"/> remain, through the guild's own
    /// RemoveCharacter and the mission runner, as a month-end drop would. Keeping 0 dissolves the guild: the game-over popover appears.
    /// </summary>
    public static void SetRosterSize(int keep)
    {
        var g = MockData.Guild;
        while (g.Roster.Count > System.Math.Max(0, keep))
        {
            var last = g.Roster[g.Roster.Count - 1];
            MissionPlay.Runner.RemoveParticipant(last.Agent);
            g.RemoveCharacter(last.Id);
        }
    }
    // ---- END DEBUG-ONLY ----

    /// <summary>The tag of a candidate: "Perk: Northreach" for a perk candidate, else its source (City, Slums, ...).</summary>
    public static string PerkTagText(HireCandidate c) => c.PerkDistrict != null ? $"Perk: {c.PerkDistrict}" : c.Source;

    /// <summary>
    /// The price line: the fee, and the monthly wage AFTER the guild's wages perks (South Shore), the value the month end charges; a candidate above
    /// level 1 (a perk candidate at level 2) says its level.
    /// </summary>
    public static string CostText(HireCandidate c) =>
        $"Fee {c.Fee}g \u00b7 {MockData.Guild.ScaleWage(c.Wage)}g/month" + (c.Level > 1 ? $" \u00b7 level {c.Level}" : "");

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
        // A candidate a held district adds (card "Perk engine B") is marked with the district name; the other tags are the source as before.
        top.AddChild(ListWidgets.Tag(PerkTagText(c)));
        col.AddChild(top);

        col.AddChild(ListWidgets.StatGrid(c.Scores));
        col.AddChild(ListWidgets.SkillChips(c.Skills));

        // Over the Hire button: why it is greyed.
        bool affordable = c.Fee <= MockData.Guild.Gold;
        if (!affordable)
            col.AddChild(new Label
            {
                Name = "ReasonLabel",
                Text = NotEnoughGoldText(c.Fee),
                ThemeTypeVariation = "StatusWarnLabel",
                HorizontalAlignment = HorizontalAlignment.Right,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Ignore,
            });

        var bottom = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        bottom.AddChild(new Label { Name = "CostLabel", Text = CostText(c), ThemeTypeVariation = "StatusLabel", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        var hire = new Button { Name = "HireButton", Text = "Hire", CustomMinimumSize = new Vector2(96, StoneTheme.MinTouchHeight) };
        ListWidgets.StyleGold(hire);
        hire.Disabled = !affordable;
        string id = h.Id;
        hire.Pressed += () => OnHire(id);
        bottom.AddChild(hire);
        col.AddChild(bottom);
        return card;
    }

    void OnHire(string id)
    {
        MockData.Hire(id);   // GuildState.TryHire: refused (nothing changes) when gold is below the fee
        Rebuild();
    }
}
