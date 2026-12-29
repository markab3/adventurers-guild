using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>A mission as listed for one district: whether it is locked, and the requirement text to show ("No minimum", "Needs Control 10+", ...).</summary>
public sealed record MissionOffer(MissionDef Mission, bool Locked, string Requirement);

/// <summary>
/// Which missions a district lists. Derived from the mission catalogue for ANY district (the old hand-written per-district
/// MOCK list could not cover a random start): every mission whose district types allow the district's type, locked until the
/// player's control and intel there reach the MOCK minimum the catalogue states (<see cref="MissionDef.MinControl"/>,
/// <see cref="MissionDef.MinIntel"/>), or always locked when the catalogue gives a <see cref="MissionDef.LockedReason"/>.
/// Catalogue order is kept. Pure; no rule here is owner-stated, all minimums are MOCK.
/// </summary>
public static class MissionAvailability
{
    public static IReadOnlyList<MissionOffer> For(MissionCatalogue catalogue, District district, int playerControl, int playerIntel)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(district);
        var list = new List<MissionOffer>();
        foreach (var m in catalogue.Missions)
        {
            if (!m.AllowsDistrictType(district.DistrictType)) continue;
            var needs = new List<string>();
            if (m.MinControl > 0) needs.Add($"Control {m.MinControl}+");
            if (m.MinIntel > 0) needs.Add($"Intel {m.MinIntel}+");
            bool locked = m.LockedReason != null || playerControl < m.MinControl || playerIntel < m.MinIntel;
            string text = m.LockedReason ?? (needs.Count == 0 ? "No minimum" : "Needs " + string.Join(" and ", needs));
            list.Add(new MissionOffer(m, locked, text));
        }
        return list;
    }

    /// <summary>The offers for a district of a world, using the player's real control and intel there.</summary>
    public static IReadOnlyList<MissionOffer> For(MissionCatalogue catalogue, WorldState world, District district) =>
        For(catalogue, district, world.ControlOf(world.Player.Id, district.Id), world.IntelOf(district.Id));
}
