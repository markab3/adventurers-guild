using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core;

/// <summary>
/// The five intel levels (owner statement 2026-12-30, docs/features/intel-levels.md): "Intel level 1: Who has control of a district / 2: get
/// notifications when a rival operation happens there but not what or who / 3: notifications when a rival operation happens and what it is but
/// not who / 4: notifications of rival missions what and who / 5: all rival missions plus rival holdings and characters in the district".
/// Level 0 is no intel. A higher level includes everything the lower levels give.
/// </summary>
public static class IntelLevel
{
    /// <summary>Who controls the district (the owner and last-known snapshot rule).</summary>
    public const int Owner = 1;
    /// <summary>Notices that a rival operation took place in the district, nothing more.</summary>
    public const int Notices = 2;
    /// <summary>Notices also say which mission it was.</summary>
    public const int NoticesWithMission = 3;
    /// <summary>Notices also say which guild ran it.</summary>
    public const int NoticesWithGuild = 4;
    /// <summary>Everything: running rival missions, rival holdings and rival characters in the district. The top of the scale.</summary>
    public const int Everything = 5;
}

/// <summary>How much a rival operation notice reveals at an intel level (chosen readings of the owner's levels 2, 3 and 4; level 5 reveals the same as 4).</summary>
public enum NoticeDetail
{
    /// <summary>Levels 0 and 1: no notice (a failure still notifies, see <see cref="RivalOperationNotifier"/>).</summary>
    None,
    /// <summary>Level 2: that an operation took place in the district, not what or who.</summary>
    DistrictOnly,
    /// <summary>Level 3: the mission too, not the guild.</summary>
    DistrictAndMission,
    /// <summary>Levels 4 and 5: the mission and the guild.</summary>
    DistrictMissionAndGuild,
}

/// <summary>A holding of another guild that a guild with intel 5 can see.</summary>
public sealed record VisibleHolding(string GuildId, Holding Holding);

/// <summary>A character of another guild, located in the district, that a guild with intel 5 can see (name, guild, portrait, role).</summary>
public sealed record VisibleCharacter(string GuildId, string CharacterId, string Name, string Role, int PortraitId);

/// <summary>A mission of another guild currently running in the district, visible at intel 5.</summary>
public sealed record VisibleMission(string GuildId, string MissionId, string MissionName, GameDate StartDate, GameDate FinishDate);

/// <summary>
/// What one guild knows of one district (card "Intel levels, character locations, rival operation notices as logic"). Built by
/// <see cref="WorldState.IntelViewOf"/> for ANY guild, the player or a rival. Everything higher includes the lower: level 1+ the controlling guild
/// (<see cref="Owner"/>, the existing owner and last-known snapshot rule), level 2+ notices (<see cref="Notices"/> says how much they reveal), and at level 5
/// the other guilds' holdings, characters and running missions in the district. Holdings, characters and missions of the viewing guild itself are never in
/// the view, and neither are those of an eliminated guild. At levels below 5 the three lists are empty.
/// </summary>
public sealed record IntelView(
    string GuildId, string DistrictId, int Level, DistrictVisibility Owner, NoticeDetail Notices,
    IReadOnlyList<VisibleHolding> Holdings, IReadOnlyList<VisibleCharacter> Characters, IReadOnlyList<VisibleMission> Missions)
{
    /// <summary>True from level 2: the guild is told when a rival operation completes in the district.</summary>
    public bool NotificationsEnabled => Level >= IntelLevel.Notices;

    /// <summary>True at level 5: the holdings, characters and running missions of the other guilds are visible.</summary>
    public bool SeesContents => Level >= IntelLevel.Everything;

    /// <summary>The detail a notice carries at an intel level: none below 2, district only at 2, plus the mission at 3, plus the guild at 4 and 5.</summary>
    public static NoticeDetail DetailFor(int level) =>
        level >= IntelLevel.NoticesWithGuild ? NoticeDetail.DistrictMissionAndGuild
        : level >= IntelLevel.NoticesWithMission ? NoticeDetail.DistrictAndMission
        : level >= IntelLevel.Notices ? NoticeDetail.DistrictOnly
        : NoticeDetail.None;
}
