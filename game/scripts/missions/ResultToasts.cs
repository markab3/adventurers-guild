using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// Result cards for finished missions (chosen, owner may change: a stone card that stays until dismissed, not a
/// modal dialog, so the game clock and the other screens stay usable). One card per finished mission, newest at the
/// bottom of the content area: success or failure, the reward, the consequences (who was wounded or imprisoned and
/// until when, control lost) and any level-up now pending. Text comes from the Core <see cref="MissionResult"/>.
/// </summary>
public partial class ResultToasts : Control
{
    public const string CardGroup = "result_toast";

    VBoxContainer _stack = null!;
    int _count;

    public override void _Ready()
    {
        Name = "ResultToasts";
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _stack = new VBoxContainer { Name = "Stack", MouseFilter = MouseFilterEnum.Ignore, GrowVertical = GrowDirection.Begin };
        _stack.AddThemeConstantOverride("separation", 6);
        _stack.SetAnchorsPreset(LayoutPreset.BottomWide);
        _stack.OffsetLeft = 6;
        _stack.OffsetRight = -6;
        _stack.OffsetBottom = -6;
        AddChild(_stack);
        MissionPlay.Finished += OnFinished;
        MissionPlay.MonthPaid += OnMonthPaid;
    }

    public override void _ExitTree()
    {
        MissionPlay.Finished -= OnFinished;
        MissionPlay.MonthPaid -= OnMonthPaid;
    }

    // ---- Month-end card (chosen, owner may change): same stone card style and Dismiss button as a mission result.
    // It never shows while a mission result card is showing; it waits in a queue (oldest first) and appears when the
    // last mission card is dismissed. Only one month-end card shows at a time. The game keeps running meanwhile.
    public const string MonthCardGroup = "month_end_toast";
    readonly Queue<MonthEndResult> _monthQueue = new();

    /// <summary>The month-end cards currently shown (0 or 1).</summary>
    public IReadOnlyList<Control> MonthCards => _stack.GetChildren().OfType<Control>().Where(c => c.IsInGroup(MonthCardGroup)).ToList();

    /// <summary>Month-end results waiting behind a mission result card or another month-end card.</summary>
    public int QueuedMonthCards => _monthQueue.Count;

    /// <summary>True when no result card is showing and none is queued.</summary>
    public bool IsClear => Cards.Count == 0 && MonthCards.Count == 0 && _monthQueue.Count == 0;

    /// <summary>Raised when a dismissal leaves no card showing and none queued (the game-over popover waits for this).</summary>
    public event System.Action? Cleared;

    void NotifyIfClear()
    {
        if (IsClear) Cleared?.Invoke();
    }

    /// <summary>Same as <see cref="QueuedMonthCards"/>, callable from the GDScript integration tests (they cannot read C# properties).</summary>
    public int QueuedMonthCardCount() => _monthQueue.Count;

    void OnMonthPaid(MonthEndResult r)
    {
        _monthQueue.Enqueue(r);
        ShowNextMonthCard();
    }

    void ShowNextMonthCard()
    {
        if (_monthQueue.Count == 0 || Cards.Count > 0 || MonthCards.Count > 0) return;
        _stack.AddChild(MakeMonthCard(_monthQueue.Dequeue()));
    }

    /// <summary>The text lines of a month-end card, in order (also used by tests). First is the headline.</summary>
    public static List<string> MonthLines(MonthEndResult r)
    {
        var lines = new List<string>
        {
            $"Wages paid for {GameDate.NameOfMonth(r.Month)} {r.Year}: {r.TotalPaid:N0}",
        };
        foreach (var d in r.Dropped)
            lines.Add($"{d.Name} left the guild: wages could not be paid");
        lines.Add($"Gold before: {r.GoldBefore:N0}, after: {r.GoldAfter:N0}");
        foreach (var reward in r.Rewards)
        {
            if (reward.Gold > 0) lines.Add($"{reward.Label}: +{reward.Gold:N0} gold");
            if (reward.ExtraRecruits > 0) lines.Add($"{reward.Label}: {reward.ExtraRecruits} extra recruits available");
        }
        if (r.RosterEmpty)
            lines.Add("The guild has no characters left.");
        return lines;
    }

    Control MakeMonthCard(MonthEndResult r)
    {
        var card = new PanelContainer { Name = $"MonthEndToast_{_count++}", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddToGroup(MonthCardGroup);
        card.SetMeta("month", r.Month);
        card.SetMeta("year", r.Year);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            pad.AddThemeConstantOverride("margin_" + side, 8);
        pad.AddChild(box);
        card.AddChild(pad);

        var lines = MonthLines(r);
        var title = new Label { Name = "MonthTitle", Text = lines[0], ThemeTypeVariation = "HeadingLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        title.AddThemeColorOverride("font_color", r.Dropped.Count == 0 ? StoneTheme.Gold : StoneTheme.Warn);
        box.AddChild(title);

        // Each dropped character: portrait and the line (lines[1..1+Dropped.Count]).
        for (int i = 0; i < r.Dropped.Count; i++)
        {
            var row = new HBoxContainer { Name = $"Dropped_{r.Dropped[i].Id}", MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(new PortraitView { Name = "Portrait", PortraitId = r.Dropped[i].PortraitId });
            row.AddChild(new Label
            {
                Name = "DroppedLabel",
                Text = lines[1 + i],
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            });
            box.AddChild(row);
        }
        for (int i = 1 + r.Dropped.Count; i < lines.Count; i++)
            box.AddChild(new Label
            {
                Name = i == 1 + r.Dropped.Count ? "GoldLine" : lines[i].StartsWith("The guild has no") ? "EmptyLine" : "RewardLine",
                Text = lines[i],
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                ThemeTypeVariation = i == 1 + r.Dropped.Count ? "HintLabel" : "Label",
            });

        var ok = new Button { Name = "DismissButton", Text = "Dismiss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        ok.Pressed += () =>
        {
            _stack.RemoveChild(card);
            card.QueueFree();
            ShowNextMonthCard();
            NotifyIfClear();
        };
        box.AddChild(ok);
        return card;
    }

    /// <summary>The cards currently shown, oldest first.</summary>
    public IReadOnlyList<Control> Cards => _stack.GetChildren().OfType<Control>().Where(c => c.IsInGroup(CardGroup)).ToList();

    void OnFinished(MissionResult result) => _stack.AddChild(MakeCard(result));

    /// <summary>The lines of a result card, in order (also used by tests). First is the headline.</summary>
    public static List<string> Lines(MissionResult r)
    {
        var lines = new List<string>();
        string where = MissionPlay.DistrictName(r.DistrictId);
        lines.Add($"{r.MissionName}: {(r.Success ? "success" : "failure")}");
        lines.Add($"{where} \u00b7 {r.FinishedOn}");
        if (r.Success)
            lines.Add(r.GoldGained > 0 ? $"Reward: {r.GoldGained} gold" : "Reward: none");
        else if (r.Outcome is { } outcome)
            lines.Add(outcome switch
            {
                FailureOutcome.CleanGetaway => "Clean getaway",
                FailureOutcome.CloseCall => "Close call",
                FailureOutcome.FightBrokeOut => "A fight broke out",
                FailureOutcome.CharacterCaptured => "Character captured",
                FailureOutcome.CharacterWounded => "Character wounded",
                _ => "Character killed",
            });
        if (r.HoldingAdded != null)
            lines.Add($"{r.HoldingAdded} established in {where}");
        if (r.ControlLost > 0)
            lines.Add($"Control lost in {where}: {r.ControlLost}");
        if (r.Affected is { Outcome: CharacterOutcome.Killed } dead)
            lines.Add($"{dead.Name} was killed");
        foreach (var p in r.Participants)
        {
            if (p.Outcome == CharacterOutcome.Unharmed || p.AvailableOn is not { } back) continue;
            int days = MissionProgress.DaysUntil(back, r.FinishedOn);
            string what = p.Outcome == CharacterOutcome.Imprisoned ? "is imprisoned" : "is wounded";
            lines.Add($"{p.Name} {what}, back in {MissionProgress.Days(days)} ({back})");
        }
        foreach (var p in r.Participants.Where(p => p.GainedLevelUp))
            lines.Add($"{p.Name} can level up (Guild screen)");
        return lines;
    }

    Control MakeCard(MissionResult r)
    {
        var card = new PanelContainer { Name = $"ResultToast_{_count++}", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddToGroup(CardGroup);
        card.SetMeta("mission", r.MissionId);
        card.SetMeta("success", r.Success);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            pad.AddThemeConstantOverride("margin_" + side, 8);
        pad.AddChild(box);
        card.AddChild(pad);

        var lines = Lines(r);
        var title = new Label { Name = "ResultTitle", Text = lines[0], ThemeTypeVariation = "HeadingLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        title.AddThemeColorOverride("font_color", r.Success ? StoneTheme.Gold : StoneTheme.Warn);
        box.AddChild(title);
        for (int i = 1; i < lines.Count; i++)
        {
            var l = new Label
            {
                Name = i == 1 ? "ResultWhere" : "ResultLine",
                Text = lines[i],
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                ThemeTypeVariation = i == 1 ? "HintLabel" : "Label",
            };
            if (lines[i].Contains("level up")) l.AddThemeColorOverride("font_color", new Color("7fd17f"));
            box.AddChild(l);
        }
        var ok = new Button { Name = "DismissButton", Text = "Dismiss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        ok.Pressed += () =>
        {
            _stack.RemoveChild(card);
            card.QueueFree();
            ShowNextMonthCard();   // a month-end card that waited behind the mission results
            NotifyIfClear();
        };
        box.AddChild(ok);
        return card;
    }
}
