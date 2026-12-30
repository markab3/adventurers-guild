using System;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// A plain drawing layer: a <see cref="Node2D"/> that runs a painter callback when Godot asks it to redraw.
/// Godot keeps the recorded draw commands until <see cref="CanvasItem.QueueRedraw"/> is called, so a layer
/// that only moves or scales (pan and zoom) costs no redraw. It takes no input (Node2D is not a Control),
/// so a layer can never intercept a tap.
/// </summary>
public partial class MapLayer : Node2D
{
    /// <summary>Draws this layer; receives the layer as the canvas.</summary>
    public Action<CanvasItem>? Painter;

    public override void _Draw() => Painter?.Invoke(this);
}
