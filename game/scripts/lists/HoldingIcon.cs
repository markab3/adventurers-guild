using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// A small icon per holding kind in the stone style, drawn in code (no art exists): a keep with a crenellated top for the
/// Headquarters, a crate for a Storehouse, a house with a door for a Safehouse. 36 px square on a dark stone tile.
/// Shapes and colours chosen, owner may change.
/// </summary>
public partial class HoldingIcon : Control
{
    public const float Side = 36;

    /// <summary>The holding kind (<see cref="Holding.HeadquartersKind"/>, <see cref="Holding.StorehouseKind"/> or <see cref="Holding.SafehouseKind"/>).</summary>
    public string Kind { get; set; } = Holding.HeadquartersKind;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var tile = new Rect2(Vector2.Zero, new Vector2(Side, Side));
        DrawRect(tile, new Color(0.08f, 0.07f, 0.06f));
        DrawRect(tile, new Color("0d0b08"), false, 1);
        var line = new Color("0d0b08");
        switch (Kind)
        {
            case Holding.StorehouseKind:
            {
                // A crate: tan box with a plank cross and a dark outline.
                var box = new Rect2(8, 10, 20, 18);
                DrawRect(box, new Color("a8834a"));
                DrawRect(box, line, false, 1.5f);
                DrawLine(new Vector2(8, 10), new Vector2(28, 28), line, 1.5f);
                DrawLine(new Vector2(28, 10), new Vector2(8, 28), line, 1.5f);
                DrawLine(new Vector2(18, 10), new Vector2(18, 28), line, 1f);
                break;
            }
            case Holding.SafehouseKind:
            {
                // A house: grey-green walls, a roof triangle and a gold door.
                var wall = new Rect2(9, 18, 18, 11);
                DrawRect(wall, new Color("6f7d6a"));
                DrawRect(wall, line, false, 1.5f);
                var roof = new[] { new Vector2(6, 19), new Vector2(18, 7), new Vector2(30, 19) };
                DrawColoredPolygon(roof, new Color("4f4a42"));
                DrawPolyline(new[] { roof[0], roof[1], roof[2], roof[0] }, line, 1.5f);
                DrawRect(new Rect2(15, 22, 6, 7), StoneTheme.Gold);
                break;
            }
            default:
            {
                // The headquarters: a keep with three crenellations and a gate.
                var wall = new Rect2(8, 15, 20, 14);
                DrawRect(wall, new Color("8c8478"));
                DrawRect(wall, line, false, 1.5f);
                foreach (float x in new[] { 8f, 15.5f, 23f })
                {
                    var merlon = new Rect2(x, 9, 5, 7);
                    DrawRect(merlon, new Color("8c8478"));
                    DrawRect(merlon, line, false, 1.5f);
                }
                DrawRect(new Rect2(15, 21, 6, 8), StoneTheme.Gold);
                break;
            }
        }
    }
}
