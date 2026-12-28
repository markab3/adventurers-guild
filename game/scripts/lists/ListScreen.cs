using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Common frame for a list screen: padded column with a heading row (title left, hint right) over a scrolling
/// list. Subclasses fill <see cref="List"/> in <c>Rebuild</c>, which runs whenever the screen becomes visible.
/// </summary>
public abstract partial class ListScreen : Control
{
    protected VBoxContainer Frame = null!;
    protected Label Title = null!;
    protected Label Aside = null!;
    protected VBoxContainer List = null!;
    protected ScrollContainer Scroll = null!;

    protected abstract string HeadingText { get; }
    protected abstract void Rebuild();

    public override void _Ready()
    {
        var margin = new MarginContainer { Name = "Margin", MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 8);
        AddChild(margin);

        Frame = new VBoxContainer { Name = "Frame" };
        Frame.AddThemeConstantOverride("separation", 6);
        margin.AddChild(Frame);

        var head = new HBoxContainer { Name = "Header", MouseFilter = MouseFilterEnum.Ignore };
        Title = new Label { Name = "Title", Text = HeadingText, ThemeTypeVariation = "HeadingLabel" };
        head.AddChild(Title);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        Aside = new Label { Name = "Aside", ThemeTypeVariation = "HintLabel" };
        head.AddChild(Aside);
        Frame.AddChild(head);

        Scroll = new ScrollContainer
        {
            Name = "Scroll",
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        List = new VBoxContainer { Name = "List", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        List.AddThemeConstantOverride("separation", 6);
        Scroll.AddChild(List);
        Frame.AddChild(Scroll);

        VisibilityChanged += () => { if (Visible) Rebuild(); };
        Rebuild();
    }

    /// <summary>Empties the list immediately (removed nodes are freed later).</summary>
    protected void Clear()
    {
        foreach (var child in List.GetChildren())
        {
            List.RemoveChild(child);
            child.QueueFree();
        }
    }
}
