using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// The target a mission start request carries (docs/features/mission-resolution.md): Root Out Enemy Holding names a guild and one of its
/// holdings (<see cref="HoldingId"/>); Call in Hit names a guild and one of its characters (<see cref="CharacterId"/>).
/// </summary>
public sealed record MissionTarget(string GuildId, string? HoldingId = null, string? CharacterId = null);

/// <summary>
/// Which targets a guild may choose for a mission that needs one (<see cref="MissionDef.NeedsTarget"/>), in a district. Owner statements: Call in Hit
/// "Eliminate an enemy agent", Root Out Enemy Holding "Attempt to remove an enemy's holding from a district"; owner 2026-12-30: at intel level 5 a guild
/// sees "all rival missions plus rival holdings and characters in the district". Chosen, owner may change: level 5 is the ONLY level that shows them, so
/// both missions need the acting guild's intel in the district to be <see cref="MinIntel"/> (5) and are listed locked "Need intel 5 here" below it. The
/// target list is built from the guild's <see cref="IntelView"/> at level 5: Root Out lists the holdings of other guilds in the district, Call in Hit the
/// characters of other guilds located in the district. Never the acting guild's own holdings or characters; never a guild that is already eliminated.
/// Pure: reads the world.
/// </summary>
public static class MissionTargets
{
    /// <summary>The guild's own intel in the district needed to list targets there: the top level, 5 (chosen from the owner's level 5).</summary>
    public const int MinIntel = IntelLevel.Everything;

    /// <summary>Requirement text of a target mission while the guild's intel in the district is below <see cref="MinIntel"/>.</summary>
    public const string NeedIntelHere = "Need intel 5 here";

    /// <summary>Requirement text of a target mission when the guild has intel 5 but sees no valid target in the district (chosen).</summary>
    public const string NoTargetHere = "No target here";

    /// <summary>
    /// The valid targets for <paramref name="guildId"/> running <paramref name="mission"/> in the district, in guild list order, then holding or
    /// roster order. Empty when the mission needs no target, the guild's intel there is below <see cref="MinIntel"/>, or nothing qualifies.
    /// </summary>
    public static IReadOnlyList<MissionTarget> Valid(WorldState world, string guildId, MissionDef mission, string districtId)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(mission);
        var list = new List<MissionTarget>();
        if (mission.NeedsTarget == null) return list;
        var me = world.FindGuild(guildId);
        if (me == null || !me.IsStanding || world.Map.Find(districtId) == null) return list;
        if (world.IntelOf(guildId, districtId) < MinIntel) return list;
        var view = world.IntelViewOf(guildId, districtId);
        if (mission.NeedsTarget == MissionDef.TargetHolding)
            foreach (var h in view.Holdings) list.Add(new MissionTarget(h.GuildId, h.Holding.Id));
        else
            foreach (var c in view.Characters) list.Add(new MissionTarget(c.GuildId, null, c.CharacterId));
        return list;
    }

    /// <summary>The reason a target mission lists no target for the guild here: "Need intel 5 here" below level 5, else "No target here".</summary>
    public static string NoTargetReason(WorldState world, string guildId, string districtId) =>
        world.IntelOf(guildId, districtId) < MinIntel ? NeedIntelHere : NoTargetHere;

    /// <summary>True when <paramref name="target"/> is one of the valid targets (same guild, same holding, same character).</summary>
    public static bool IsValid(WorldState world, string guildId, MissionDef mission, string districtId, MissionTarget? target) =>
        target != null && Valid(world, guildId, mission, districtId).Any(t => t == target);
}
