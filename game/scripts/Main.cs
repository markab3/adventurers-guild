using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild;

public partial class Main : Control
{
    public override void _Ready()
    {
        var label = GetNode<Label>("%PanelLabel");
        var button = GetNode<Button>("%PanelButton");
        label.Text = Greeter.Greeting("Guild");
        button.Pressed += () => label.Text = Greeter.Greeting("Thief");
    }
}
