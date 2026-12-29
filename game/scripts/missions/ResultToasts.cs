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
    }

    public override void _ExitTree() => MissionPlay.Finished -= OnFinished;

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
        else if (r.Failure == null)
            lines.Add("No further consequences");
        if (r.ControlLost > 0)
            lines.Add($"Control lost in {where}: {r.ControlLost}");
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
        };
        box.AddChild(ok);
        return card;
    }
}
