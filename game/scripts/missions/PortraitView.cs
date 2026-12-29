using System.Collections.Generic;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// A character portrait: the owner-supplied art <c>res://assets/portraits/portrait_NN.png</c> drawn in a square
/// frame with a thin carved-gold border. The art is square, so the frame is square (chosen, owner may change;
/// the mockups used 6:7) and nothing is cropped. The textures keep their native size (322 to 400 px) and are
/// scaled at draw time with linear filtering and mipmaps. An id outside the portrait set draws a plain dark
/// square.
/// </summary>
public partial class PortraitView : Control
{
    public const string PathFormat = "res://assets/portraits/portrait_{0:00}.png";
    public const float FrameSize = 56f;

    static readonly Dictionary<int, Texture2D?> Cache = new();

    /// <summary>1-based portrait id (1 is portrait_01.png).</summary>
    public int PortraitId { get; set; }

    public PortraitView()
    {
        CustomMinimumSize = new Vector2(FrameSize, FrameSize);
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>The texture for an id, loaded once; null when the file does not exist.</summary>
    public static Texture2D? TextureFor(int id)
    {
        if (!Cache.TryGetValue(id, out var tex))
        {
            string path = string.Format(PathFormat, id);
            tex = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
            Cache[id] = tex;
        }
        return tex;
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, new Color("0d0b08"));
        var tex = TextureFor(PortraitId);
        if (tex != null) DrawTextureRect(tex, rect, false);
        // Carved gold frame: a dark outer line, a gold line inside it.
        DrawRect(rect, new Color("0d0b08"), false, 2);
        DrawRect(rect.Grow(-2), new Color("b8913a"), false, 1.5f);
    }
}
