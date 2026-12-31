using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// The target a mission start request carries (docs/features/mission-resolution.md): Root Out Enemy Holding names a guild and one of its
/// holdings (<see cref="HoldingId"/>); Call in Hit names a guild only (<see cref="HoldingId"/> is null).
/// </summary>
public sealed record MissionTarget(string GuildId, string? HoldingId = null);

/// <summary>
/// Which targets a guild may choose for a mission that needs one (<see cref="MissionDef.NeedsTarget"/>), in a district (interpretations
/// chosen, owner may change; owner statements: Call in Hit "Eliminate an enemy agent", Root Out Enemy Holding "Attempt to remove an
/// enemy's holding from a district", and to know who holds a district a guild needs intel there). A guild may target only where its own
/// intel in the district is at least <see cref="MinIntel"/>; it then knows the holdings there. Never the acting guild's own holdings or
/// characters; never a guild that is already eliminated. Pure: reads the world.
/// </summary>
public static class MissionTargets
{
    /// <summary>Requirement text of a target mission with no known valid target in the district.</summary>
    public const string NeedIntelHere = "Need intel here";

    /// <summary>The guild's own intel in the district needed to know the targets there (chosen: 1).</summary>
    public const int MinIntel = 1;

    /// <summary>
    /// The valid targets for <paramref name="guildId"/> running <paramref name="mission"/> in the district, in guild list then holding order.
    /// Root Out: every holding of another standing guild in the district. Call in Hit: every other standing guild with a presence in
    /// the district (a holding there, or control there at or above the territory threshold). Empty when the mission needs no target, the
    /// guild's intel there is below <see cref="MinIntel"/>, or nothing qualifies.
    /// </summary>
    public static IReadOnlyList<MissionTarget> Valid(WorldState world, string guildId, MissionDef mission, string districtId)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(mission);
        var list = new List<MissionTarget>();
        if (mission.NeedsTarget == null) return list;
        var me = world.FindGuild(guildId);
        if (me == null || !me.IsStanding || world.Map.Find(districtId) == null) return list;
        if (mission.NeedsIntel && world.IntelOf(guildId, districtId) < MinIntel) return list;
        foreach (var other in world.Guilds)
        {
            if (other.Id == guildId || !other.IsStanding || other.IsEliminated) continue;
            if (mission.NeedsTarget == MissionDef.TargetHolding)
            {
                foreach (var h in other.Holdings)
                    if (h.DistrictId == districtId) list.Add(new MissionTarget(other.Id, h.Id));
            }
            else if (other.Holdings.Any(h => h.DistrictId == districtId) || world.ControlOf(other.Id, districtId) >= world.Settings.ControlThreshold)
                list.Add(new MissionTarget(other.Id));
        }
        return list;
    }

    /// <summary>True when <paramref name="target"/> is one of the valid targets (same guild, same holding).</summary>
    public static bool IsValid(WorldState world, string guildId, MissionDef mission, string districtId, MissionTarget? target) =>
        target != null && Valid(world, guildId, mission, districtId).Any(t => t.GuildId == target.GuildId && t.HoldingId == target.HoldingId);
}
