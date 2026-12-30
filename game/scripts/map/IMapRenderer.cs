using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild.Map;

public enum DisplayOwner { Neutral, You, Rival, Unknown }

/// <summary>
/// What the renderer needs to know about one district. Built from mock data for now; later from
/// game state. Holds no rules: <see cref="IsTerritory"/> is decided by the caller.
/// </summary>
public sealed record DistrictDisplay(
    DisplayOwner Owner,
    Color OwnerColor,
    int Control,
    int ControlMax,
    bool IsTerritory,
    string? AgeLabel,
    bool IsHeadquarters,
    bool HasStorehouse = false,
    bool HasSafehouse = false);

/// <summary>
/// Everything one draw pass needs. <see cref="Fit"/> is the current pan and zoom (map space to view
/// space, from <see cref="MapCamera"/>); <see cref="ViewSize"/> is the size of the canvas in view pixels.
/// </summary>
public sealed record MapScene(
    CityMap Map,
    MapFit Fit,
    Vector2 ViewSize,
    IReadOnlyDictionary<string, DistrictDisplay> Display,
    string? SelectedId);

/// <summary>
/// The look of the map. <see cref="MapView"/> owns input, camera and hit testing and hands drawing to
/// one of these, so the flat placeholder look can later be replaced by a medieval city map look
/// without touching selection, gestures or the action pane.
/// </summary>
public interface IMapRenderer
{
    /// <summary>Called when the map or the display data changes (not on every pan or zoom). Rebuild any caches.</summary>
    void Prepare(MapScene scene);

    /// <summary>
    /// Draws the whole map onto <paramref name="canvas"/> in the canvas' local (view) space, using
    /// <see cref="MapScene.Fit"/>. Called again on every pan or zoom step, so keep it cheap.
    /// </summary>
    void Draw(CanvasItem canvas, MapScene scene);

    /// <summary>Called when this renderer is replaced: remove anything it added to the canvas. Default: nothing to remove.</summary>
    void Detach() { }

    /// <summary>A named work counter of the renderer (for example how often the static layer was redrawn); 0 when unknown. For tests and measurement only.</summary>
    long Counter(string name) => 0;
}
