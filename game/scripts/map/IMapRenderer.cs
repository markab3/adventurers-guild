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
    bool IsHeadquarters);

/// <summary>Everything one draw pass needs.</summary>
public sealed record MapScene(
    CityMap Map,
    MapFit Fit,
    IReadOnlyDictionary<string, DistrictDisplay> Display,
    string? SelectedId);

/// <summary>
/// The look of the map. <see cref="MapView"/> owns input, layout and hit testing and hands drawing to
/// one of these, so the flat placeholder look can later be replaced by a medieval city map look
/// without touching selection or the action pane.
/// </summary>
public interface IMapRenderer
{
    /// <summary>Called when the map, the display data or the fit changes. Rebuild any caches.</summary>
    void Prepare(MapScene scene);

    /// <summary>Draws the whole map onto <paramref name="canvas"/> in the canvas' local (view) space.</summary>
    void Draw(CanvasItem canvas, MapScene scene);
}
