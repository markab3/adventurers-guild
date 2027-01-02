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

    /// <summary>Raised when a popup the player must clear is queued or shown (a result card, a month-end card, a loss card): Main pauses the clock (<see cref="AutoPause"/>).</summary>
    public event System.Action? PopupShown;

    /// <summary>Raised when the player dismisses one such popup (each <see cref="PopupShown"/> is matched by one of these).</summary>
    public event System.Action? PopupDismissed;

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
        MissionPlay.LossNotice += OnLoss;
    }

    public override void _ExitTree()
    {
        MissionPlay.Finished -= OnFinished;
        MissionPlay.MonthPaid -= OnMonthPaid;
        MissionPlay.LossNotice -= OnLoss;
    }

    // ---- Loss card (chosen, owner may change; the owner has not asked for notifications): a stone card when a rival's mission destroys one of
    // the player's holdings ("Your Safehouse in Docks was destroyed") or kills one of the player's characters ("<name> was killed by <guild>").
    // Same look and Dismiss button as a result card; never about rival-against-rival events. It stays until dismissed and the game-over popover waits for it.
    public const string LossCardGroup = "loss_toast";

    /// <summary>The loss cards currently shown, oldest first.</summary>
    public IReadOnlyList<Control> LossCards => _stack.GetChildren().OfType<Control>().Where(c => c.IsInGroup(LossCardGroup)).ToList();

    void OnLoss(EventEntry e)
    {
        var card = new PanelContainer { Name = $"LossToast_{_count++}", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddToGroup(LossCardGroup);
        card.SetMeta("kind", e.Kind.ToString());
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            pad.AddThemeConstantOverride("margin_" + side, 8);
        pad.AddChild(box);
        card.AddChild(pad);
        var title = new Label { Name = "LossTitle", Text = e.CardText ?? e.Text, ThemeTypeVariation = "HeadingLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        title.AddThemeColorOverride("font_color", StoneTheme.Warn);
        box.AddChild(title);
        box.AddChild(new Label { Name = "LossDate", Text = e.Date.ToString(), ThemeTypeVariation = "HintLabel" });
        var ok = new Button { Name = "DismissButton", Text = "Dismiss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        ok.Pressed += () =>
        {
            _stack.RemoveChild(card);
            card.QueueFree();
            PopupDismissed?.Invoke();
            NotifyIfClear();
        };
        box.AddChild(ok);
        _stack.AddChild(card);
        PopupShown?.Invoke();
    }

    // ---- Month-end card (chosen, owner may change): same stone card style and Dismiss button as a mission result.
    // It never shows while a mission result card is showing; it waits in a queue (oldest first) and appears when the
    // last mission card is dismissed. Only one month-end card shows at a time. The game keeps running meanwhile.
    public const string MonthCardGroup = "month_end_toast";

    /// <summary>Most income lines the month-end card shows before it scrolls (chosen: 4 lines, about 96 px, so the card fits a 360 px wide, 640 px high phone). Only the Headquarters and the Docks pay gold since 2027-01-02.</summary>
    public const int MonthRewardMaxLines = 4;
    const float MonthRewardLineHeight = 24;
    const int MonthRewardFontSize = 15;
    readonly Queue<MonthEndResult> _monthQueue = new();

    /// <summary>The month-end cards currently shown (0 or 1).</summary>
    public IReadOnlyList<Control> MonthCards => _stack.GetChildren().OfType<Control>().Where(c => c.IsInGroup(MonthCardGroup)).ToList();

    /// <summary>Month-end results waiting behind a mission result card or another month-end card.</summary>
    public int QueuedMonthCards => _monthQueue.Count;

    /// <summary>True when no result card is showing and none is queued.</summary>
    public bool IsClear => Cards.Count == 0 && MonthCards.Count == 0 && _monthQueue.Count == 0 && LossCards.Count == 0;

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
        PopupShown?.Invoke();   // a queued card counts: the clock is paused now, also while a result card waits ahead of it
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
            if (reward.GrantIntel > 0 && reward.IntelDistrictName != null) lines.Add($"{reward.Label}: +{reward.GrantIntel} intel in {reward.IntelDistrictName}");
        }
        if (r.RosterEmpty)
            lines.Add("The guild has no characters left.");
        return lines;
    }

    static Label MakeRewardLine(string line)
    {
        var l = new Label { Name = "RewardLine", Text = line, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(0, MonthRewardLineHeight) };
        l.AddThemeFontSizeOverride("font_size", MonthRewardFontSize);   // small, one line each: a long district name is cut with an ellipsis, so every line has the same height
        return l;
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
        int first = 1 + r.Dropped.Count;
        box.AddChild(new Label { Name = "GoldLine", Text = lines[first], AutowrapMode = TextServer.AutowrapMode.WordSmart, ThemeTypeVariation = "HintLabel" });
        // The income lines (since 2027-01-02 only the Headquarters and the Docks pay gold, so at most two; the limit stays for data that adds more) sit in a scroll box of at most MonthRewardMaxLines lines, so the card
        // stays compact on a 360 px phone (chosen, owner may change); the "no characters left" line stays below it.
        var rewards = lines.Skip(first + 1).Where(l => !l.StartsWith("The guild has no")).ToList();
        if (rewards.Count > 0)
        {
            var scroll = new StoneScroll
            {
                Name = "RewardScroll",
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0, Mathf.Min(rewards.Count, MonthRewardMaxLines) * MonthRewardLineHeight),
            };
            var list = new VBoxContainer { Name = "RewardList", SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            list.AddThemeConstantOverride("separation", 0);
            foreach (var line in rewards)
                list.AddChild(MakeRewardLine(line));
            scroll.AddChild(list);
            box.AddChild(scroll);
        }
        foreach (var line in lines.Skip(first + 1).Where(l => l.StartsWith("The guild has no")))
            box.AddChild(new Label { Name = "EmptyLine", Text = line, AutowrapMode = TextServer.AutowrapMode.WordSmart });

        var ok = new Button { Name = "DismissButton", Text = "Dismiss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        ok.Pressed += () =>
        {
            _stack.RemoveChild(card);
            card.QueueFree();
            PopupDismissed?.Invoke();
            ShowNextMonthCard();
            NotifyIfClear();
        };
        box.AddChild(ok);
        return card;
    }

    /// <summary>The cards currently shown, oldest first.</summary>
    public IReadOnlyList<Control> Cards => _stack.GetChildren().OfType<Control>().Where(c => c.IsInGroup(CardGroup)).ToList();

    void OnFinished(MissionResult result)
    {
        _stack.AddChild(MakeCard(result));
        PopupShown?.Invoke();
    }

    /// <summary>The lines of a result card, in order (also used by tests). First is the headline.</summary>
    public static List<string> Lines(MissionResult r)
    {
        var lines = new List<string>();
        string where = MissionPlay.DistrictName(r.DistrictId);
        lines.Add($"{r.MissionName}: {(r.Success ? "success" : "failure")}");
        lines.Add($"{where} \u00b7 {r.FinishedOn}");
        if (r.Success)
        {
            lines.Add(r.GoldGained > 0 ? $"Reward: {r.GoldGained} gold" : "Reward: none");
            foreach (var perk in r.Perks.Where(p => p.Kind is PerkKinds.PayoutScale or PerkKinds.ControlGainBonus or PerkKinds.XpScale))
                lines.Add(perk.Text);   // "Perk: Moonstone x2", "Perk: Citadel +5", "Perk: Big Hill +25% XP"
            if (r.MissionId == MissionRunner.GatherIntelMissionId)
                lines.Add($"Intel +{MissionRunner.GatherIntelAmount} in {where}");
            // The effects of the district missions (card "Unique district missions and Bribe Officials"): intel given, a prisoner freed, infamy lowered, bonus XP.
            foreach (var g in r.Intel.Where(g => g.Amount > 0))
                lines.Add($"Intel +{g.Amount} in {MissionPlay.DistrictName(g.DistrictId)}");
            if (r.FreedCharacter != null) lines.Add($"{r.FreedCharacter} is freed");
            var def = MissionPlay.Catalogue.Find(r.MissionId);
            if (r.InfamyChange < 0) lines.Add($"Infamy {r.InfamyChange}");   // "Infamy -1": the status bar pips follow
            else if (def != null && MissionEffectRules.Find(def, MissionEffectKinds.InfamyDelta) is { Amount: < 0 }) lines.Add("Infamy is already 0");
            if (def != null && MissionEffectRules.BonusXp(def) > 0) lines.Add($"Bonus XP +{MissionEffectRules.BonusXp(def)} points");
            // Each participant's share of the mission's experience points (owner 2027-01-01), extras included.
            foreach (var p in r.Participants)
                lines.Add($"{p.Name} +{ExperienceRules.Format(p.Experience)} XP");
        }
        else if (r.Outcome is { } outcome)
        {
            lines.Add(OutcomeName(outcome));
            lines.Add($"Failure score: {r.Score}");
            if (r.SafehouseApplied)
                lines.Add($"Safehouse bonus +{(r.SafehouseBonus > 0 ? r.SafehouseBonus : MissionRunner.SafehouseScoreBonus)}");
            // Failure score perks of held districts, like the Safehouse line (card "Perk engine A").
            foreach (var perk in r.Perks.Where(p => p.Kind == PerkKinds.FailureScoreBonus))
                lines.Add(perk.Text);
            // Recovery perks of held districts (card "Perk engine B"): "Perk: Temple x0.5" with the date the character is back.
            foreach (var perk in r.Perks.Where(p => p.Kind == PerkKinds.RecoveryScale))
                lines.Add(perk.Text);
            if (outcome != FailureOutcome.CleanGetaway)
                lines.Add(r.InfamyChange > 0 ? $"Infamy +{r.InfamyChange}" : "Infamy stays at the maximum");
        }
        foreach (var effect in TargetEffectLines(r)) lines.Add(effect);
        if (r.HoldingAdded != null)
            lines.Add($"{r.HoldingAdded} established in {where}");
        if (r.ControlLost > 0)
            lines.Add($"Control lost in {where}: {r.ControlLost}");
        if (AffectedLine(r) is { } hit)
            lines.Add(hit);
        foreach (var p in r.Participants.Where(p => p.GainedLevelUp))
            lines.Add(p.LevelUps > 1 ? $"{p.Name} can level up {p.LevelUps} times (Guild screen)" : $"{p.Name} can level up (Guild screen)");
        return lines;
    }

    /// <summary>
    /// What the player's own Root Out Enemy Holding or Call in Hit did (chosen wording, owner may change): "Safehouse of the Crimson Hand destroyed",
    /// "A Silver Serpents agent was eliminated", and "The Iron Syndicate has fallen" when the mission ended a guild. Only the player's own missions
    /// reach this card (rival missions have no result card), so a rival-against-rival event is never reported. Empty for any other mission or a failure.
    /// </summary>
    public static List<string> TargetEffectLines(MissionResult r)
    {
        var lines = new List<string>();
        if (!r.Success || r.TargetGuildId == null) return lines;
        var world = MissionPlay.World;
        string guild = world.FindGuild(r.TargetGuildId)?.Name ?? r.TargetGuildId;
        if (r.DestroyedHolding != null) lines.Add($"{r.DestroyedHolding} of the {guild} destroyed");
        else if (r.KilledCharacter != null) lines.Add($"A {guild} agent was eliminated");
        else lines.Add("The target was already gone");
        foreach (var id in r.EliminatedGuildIds ?? System.Array.Empty<string>())
            if (world.FindGuild(id) is { IsPlayer: false } fallen) lines.Add($"The {fallen.Name} has fallen");
        return lines;
    }

    /// <summary>The six failure outcomes in the owner's words (statement 2026-12-30).</summary>
    public static string OutcomeName(FailureOutcome outcome) => outcome switch
    {
        FailureOutcome.CleanGetaway => "Clean Getaway",
        FailureOutcome.CloseCall => "Close Call",
        FailureOutcome.FightBrokeOut => "Fight Broke Out",
        FailureOutcome.CharacterCaptured => "Character Captured",
        FailureOutcome.CharacterWounded => "Character Wounded",
        _ => "Character Killed",
    };

    /// <summary>The line about the one affected character (captured, wounded or killed), or null when no one was hit.</summary>
    public static string? AffectedLine(MissionResult r)
    {
        if (r.Affected is not { } who) return null;
        if (who.Outcome == CharacterOutcome.Killed) return $"{who.Name} was killed";
        if (who.AvailableOn is not { } back) return null;
        int days = MissionProgress.DaysUntil(back, r.FinishedOn);
        string what = who.Outcome == CharacterOutcome.Imprisoned ? "is imprisoned" : "is wounded";
        return $"{who.Name} {what}, back in {MissionProgress.Days(days)} ({back})";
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
        string? outcomeName = r.Success || r.Outcome is not { } oc ? null : OutcomeName(oc);
        string? affectedLine = AffectedLine(r);
        for (int i = 1; i < lines.Count; i++)
        {
            string text = lines[i];
            if (text == affectedLine)
            {
                // The one character hit: portrait and what happened to them (a killed character is already off the roster).
                var who = new HBoxContainer { Name = "AffectedRow", MouseFilter = MouseFilterEnum.Ignore };
                who.AddThemeConstantOverride("separation", 8);
                who.AddChild(new PortraitView { Name = "Portrait", PortraitId = MissionPlay.PortraitOf(r.Affected!.CharacterId) });
                var wl = new Label
                {
                    Name = "AffectedLabel",
                    Text = text,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    SizeFlagsVertical = SizeFlags.ShrinkCenter,
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                wl.AddThemeColorOverride("font_color", StoneTheme.Warn);
                who.AddChild(wl);
                box.AddChild(who);
                continue;
            }
            var l = new Label
            {
                Name = i == 1 ? "ResultWhere"
                    : text == outcomeName ? "OutcomeLabel"
                    : text.StartsWith("Failure score") ? "ScoreLabel"
                    : text.StartsWith("Safehouse bonus") ? "SafehouseLabel"
                    : text.StartsWith("Infamy") ? "InfamyLabel"
                    : "ResultLine",
                Text = text,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                ThemeTypeVariation = i == 1 ? "HintLabel" : text == outcomeName ? "HeadingLabel" : "Label",
            };
            if (text.Contains("level up")) l.AddThemeColorOverride("font_color", new Color("7fd17f"));
            if (text == outcomeName) l.AddThemeColorOverride("font_color", StoneTheme.Warn);
            box.AddChild(l);
        }
        var ok = new Button { Name = "DismissButton", Text = "Dismiss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        ok.Pressed += () =>
        {
            _stack.RemoveChild(card);
            card.QueueFree();
            PopupDismissed?.Invoke();
            ShowNextMonthCard();   // a month-end card that waited behind the mission results
            NotifyIfClear();
        };
        box.AddChild(ok);
        return card;
    }
}
