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
    /// <summary>Requirement text of an Establish mission whose holding already exists in the district.</summary>
    public const string AlreadyEstablished = "Already established";

    /// <summary>Requirement text of an Establish mission in a district the guild does not hold (owner 2026-12-30: "You must have control over a district to be able to establish Storehouse or Safehouse").</summary>
    public const string NeedControlHere = "Need control of this district";

    /// <summary>
    /// The offers for a district. <paramref name="holdsDistrict"/>: whether the guild holds the district (control at or above the threshold and the
    /// highest there); false locks an Establish mission and a hold-only mission (Bribe Officials, Launder the Evidence) <see cref="NeedControlHere"/>, null does not check (no world known).
    /// <paramref name="hasPrisoner"/>: whether the guild has an imprisoned character; false locks Jailbreak "Nobody to free", null does not check.
    /// <paramref name="playerHoldings"/> are the player's holdings: a mission that produces a holding
    /// the district already has is listed locked "Already established". Gold is not checked here (Start refuses with its reason).
    /// </summary>
    public static IReadOnlyList<MissionOffer> For(MissionCatalogue catalogue, District district, int playerControl, int playerIntel,
        IEnumerable<Holding>? playerHoldings = null, Func<MissionDef, bool>? hasKnownTarget = null, bool? holdsDistrict = null, bool? hasPrisoner = null)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(district);
        var holdings = playerHoldings?.ToList() ?? new List<Holding>();
        var list = new List<MissionOffer>();
        foreach (var m in catalogue.Missions)
        {
            if (!m.AllowsDistrict(district.Id, district.DistrictType)) continue;
            if (m.ProducesHolding != null && holdings.Any(h => h.Kind == m.ProducesHolding && h.DistrictId == district.Id))
            {
                list.Add(new MissionOffer(m, true, AlreadyEstablished));
                continue;
            }
            if (m.ProducesHolding != null && m.LockedReason == null && holdsDistrict == false)
            {
                list.Add(new MissionOffer(m, true, NeedControlHere));
                continue;
            }
            // Bribe Officials and Launder the Evidence are offered only to a guild that holds the district (owner: "Need control to do that").
            if (m.RequiresHold && m.LockedReason == null && holdsDistrict == false)
            {
                list.Add(new MissionOffer(m, true, NeedControlHere));
                continue;
            }
            // Jailbreak frees an imprisoned character: locked while the guild has none.
            if (MissionEffectRules.NeedsPrisoner(m) && m.LockedReason == null && hasPrisoner == false)
            {
                list.Add(new MissionOffer(m, true, MissionEffectRules.NobodyToFree));
                continue;
            }
            if (m.NeedsTarget != null && m.LockedReason == null)
            {
                // Listed everywhere its type allows, locked "Need intel 5 here" below intel 5 (only level 5 shows holdings and characters), and
                // locked "No target here" at intel 5 when the guild sees no valid target. Without the world's target lookup the intel level alone decides.
                if (playerIntel < MissionTargets.MinIntel) { list.Add(new MissionOffer(m, true, MissionTargets.NeedIntelHere)); continue; }
                if (hasKnownTarget != null && !hasKnownTarget(m)) { list.Add(new MissionOffer(m, true, MissionTargets.NoTargetHere)); continue; }
            }
            var needs = new List<string>();
            if (m.MinControl > 0) needs.Add($"Control {m.MinControl}+");
            if (m.MinIntel > 0) needs.Add($"Intel {m.MinIntel}+");
            bool locked = m.LockedReason != null || playerControl < m.MinControl || playerIntel < m.MinIntel;
            string text = m.LockedReason ?? (needs.Count == 0 ? "No minimum" : "Needs " + string.Join(" and ", needs));
            list.Add(new MissionOffer(m, locked, text));
        }
        return list;
    }

    /// <summary>The offers for a district of a world, using the player's real control and intel there and the player's holdings.</summary>
    public static IReadOnlyList<MissionOffer> For(MissionCatalogue catalogue, WorldState world, District district) =>
        For(catalogue, district, world.ControlOf(world.Player.Id, district.Id), world.IntelOf(district.Id), world.Player.Holdings,
            m => MissionTargets.Valid(world, world.Player.Id, m, district.Id).Count > 0,
            world.HolderOf(district.Id)?.Id == world.Player.Id,
            world.Player.State != null ? MissionEffectRules.HasPrisoner(world.Player.State) : null);
}
