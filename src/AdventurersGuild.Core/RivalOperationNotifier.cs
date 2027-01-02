using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core;

/// <summary>
/// One notice delivered to a guild. <see cref="IntelLevel"/> is the recipient's intel in the district at the moment of completion.
/// <see cref="MissionName"/> is null at level 2 (district only); <see cref="GuildId"/> and <see cref="GuildName"/> are null below level 4. A failure
/// notice always carries the mission and the guild. It never says whether an operation succeeded and never names an outcome or a character.
/// </summary>
public sealed record RivalOperationEvent(
    string RecipientGuildId, string DistrictId, int IntelLevel, string? MissionName, string? GuildId, string? GuildName,
    bool Failed, GameDate On, string Text)
{
    public EventKind Kind => Failed ? EventKind.RivalFailure : EventKind.RivalOperation;
}

/// <summary>
/// Raises rival operation notices (owner 2026-12-30: levels 2 to 5 give notifications; "I would rather the notice come at completion. You always get a
/// message if it fails too (who and what)"; the readings are chosen, owner may change, docs/features/intel-levels.md).
/// <list type="bullet">
/// <item>When ANY guild's mission COMPLETES in a district, every OTHER standing guild whose intel in that district is 2 or more AT THAT MOMENT gets one
/// notice: level 2 "A rival operation took place in &lt;district&gt;.", level 3 "A rival ran &lt;mission&gt; in &lt;district&gt;.", level 4 and 5
/// "&lt;guild&gt; ran &lt;mission&gt; in &lt;district&gt;." Level 1 and 0 get none. A guild's own operations never notify it.</item>
/// <item>When the mission FAILED (any failure outcome, Clean Getaway included) every other standing guild gets "The &lt;guild&gt; failed &lt;mission&gt; in
/// &lt;district&gt;." at ANY intel level, even 0. One entry only per guild and completion: the failure message wins over a level 2 to 5 notice.</item>
/// </list>
/// The player's notices go to <see cref="WorldState.Events"/>; a rival's are kept in its in-memory feed (<see cref="FeedOf"/>, last
/// <see cref="FeedCapacity"/>, information for the planner, never shown). Nothing here uses randomness: the same world gives the same notices.
/// </summary>
public sealed class RivalOperationNotifier
{
    /// <summary>Notices kept per rival (chosen: the same 100 as the Events log).</summary>
    public const int FeedCapacity = EventLog.DefaultCapacity;

    readonly WorldState _world;
    readonly Dictionary<string, List<RivalOperationEvent>> _feeds = new(StringComparer.Ordinal);

    public RivalOperationNotifier(WorldState world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>Raised for each notice, to every recipient (the player's go to the Events log through <see cref="WorldState"/>), in guild list order.</summary>
    public event Action<RivalOperationEvent>? Raised;

    /// <summary>A rival's notices, oldest first (empty for the player, an unknown guild or a rival with none). Information for the rival planner; never shown.</summary>
    public IReadOnlyList<RivalOperationEvent> FeedOf(string guildId) =>
        _feeds.TryGetValue(guildId, out var l) ? l : Array.Empty<RivalOperationEvent>();

    /// <summary>
    /// Raises the notices for a mission <paramref name="actorGuildId"/> just completed. Returns them in guild list order. Called by
    /// <see cref="MissionRunner"/> when a mission resolves; public for tests and tools.
    /// </summary>
    public IReadOnlyList<RivalOperationEvent> MissionCompleted(string actorGuildId, MissionResult result)
    {
        ArgumentNullException.ThrowIfNull(actorGuildId);
        ArgumentNullException.ThrowIfNull(result);
        var actor = _world.FindGuild(actorGuildId);
        var raised = new List<RivalOperationEvent>();
        if (actor == null) return raised;
        string district = _world.Map.Find(result.DistrictId)?.Name ?? result.DistrictId;
        foreach (var g in _world.Guilds)
        {
            if (g.Id == actorGuildId || !g.IsStanding) continue;
            int level = _world.IntelOf(g.Id, result.DistrictId);
            // freeNotices perks (North Lighthouse, card "Perk engine B"): a held perk gives the notice detail of its level for operations in districts of
            // its types even when the guild's own intel there is lower. Never less than the guild's own intel gives; failures notify everyone anyway.
            string? districtType = _world.Map.Find(result.DistrictId)?.DistrictType;
            int noticeLevel = districtType == null ? level : Math.Max(level, _world.Perks.FreeNoticeLevel(_world, g.Id, districtType));
            RivalOperationEvent? e = null;
            if (!result.Success)
                e = new RivalOperationEvent(g.Id, result.DistrictId, level, result.MissionName, actor.Id, actor.Name, true, result.FinishedOn,
                    $"The {actor.Name} failed {result.MissionName} in {district}.");
            else
                switch (IntelView.DetailFor(noticeLevel))
                {
                    case NoticeDetail.DistrictOnly:
                        e = new RivalOperationEvent(g.Id, result.DistrictId, level, null, null, null, false, result.FinishedOn,
                            $"A rival operation took place in {district}.");
                        break;
                    case NoticeDetail.DistrictAndMission:
                        e = new RivalOperationEvent(g.Id, result.DistrictId, level, result.MissionName, null, null, false, result.FinishedOn,
                            $"A rival ran {result.MissionName} in {district}.");
                        break;
                    case NoticeDetail.DistrictMissionAndGuild:
                        e = new RivalOperationEvent(g.Id, result.DistrictId, level, result.MissionName, actor.Id, actor.Name, false, result.FinishedOn,
                            $"{actor.Name} ran {result.MissionName} in {district}.");
                        break;
                }
            if (e == null) continue;
            raised.Add(e);
            if (!g.IsPlayer) Keep(g.Id, e);
            Raised?.Invoke(e);
        }
        return raised;
    }

    void Keep(string guildId, RivalOperationEvent e)
    {
        if (!_feeds.TryGetValue(guildId, out var list)) _feeds[guildId] = list = new List<RivalOperationEvent>();
        if (list.Count >= FeedCapacity) list.RemoveAt(0);
        list.Add(e);
    }
}
