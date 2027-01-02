using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// A character on the guild's roster: identity, ability scores and the <see cref="MissionAgent"/> that carries status and
/// progression. The monthly wage is not stored: it is computed from the current level (<see cref="WagePolicy"/>).
/// </summary>
public sealed class GuildMember
{
    public GuildMember(string id, string name, int portraitId, AbilityScores scores, CharacterProgression progress,
        string? locationDistrictId = null)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        PortraitId = portraitId;
        Scores = scores ?? throw new ArgumentNullException(nameof(scores));
        Agent = new MissionAgent(id, name, progress) { LocationDistrictId = locationDistrictId };
    }

    /// <summary>
    /// The district the character is in (owner 2026-12-30: "Characters have to be in a district. They start in your HQ district. They move to a
    /// district when sent on a mission there and stay until the next mission."). Null only before the guild has a Headquarters and after the
    /// character left the guild. Read from <see cref="Agent"/>, which the mission runner moves.
    /// </summary>
    public string? LocationDistrictId => Agent.LocationDistrictId;

    public string Id { get; }
    public string Name { get; }
    /// <summary>Portrait id, kept from the hire candidate.</summary>
    public int PortraitId { get; }
    public AbilityScores Scores { get; }
    /// <summary>
    /// What the character demands at each month end: <see cref="WagePolicy.Default"/> at the character's CURRENT level (owner 2026-12-30:
    /// 20 gold plus 5 per level past 1). Computed on every read, so a level-up raises it from the next month end.
    /// </summary>
    public int MonthlyWage => WagePolicy.Default.For(Agent.Progress.Level);
    /// <summary>Status and progression as the mission logic sees them.</summary>
    public MissionAgent Agent { get; }
    public CharacterStatus Status => Agent.Status;
}

/// <summary>Hired; refused for gold; or refused because the guild is dissolved (the game is over).</summary>
public enum HireOutcome { Hired, NotEnoughGold, GameOver }

/// <summary>Result of <see cref="GuildState.TryHire"/>. <see cref="Shortfall"/> is fee minus gold when refused, else 0. <see cref="Member"/> is set when hired.</summary>
public sealed record HireResult(HireOutcome Outcome, int Shortfall, GuildMember? Member)
{
    public bool Hired => Outcome == HireOutcome.Hired;
}

/// <summary>
/// The one authoritative record of the guild's gold and roster (owner statement 2026-12-29, docs/features/guild-finances.md).
/// Gold is an int and never negative. Hiring deducts the candidate's fee; mission rewards add gold
/// (<see cref="MissionRunner"/> credits them here); month-end wages are paid by <see cref="MonthEnd"/>.
/// The roster holds everyone, whatever their status (busy, wounded and imprisoned are paid too; chosen, owner may change).
/// </summary>
public sealed class GuildState
{
    readonly List<GuildMember> _roster = new();

    public GuildState(int startingGold, IEnumerable<GuildMember>? roster = null)
    {
        if (startingGold < 0) throw new ArgumentOutOfRangeException(nameof(startingGold));
        Gold = startingGold;
        if (roster != null)
            foreach (var m in roster) Add(m);
    }

    /// <summary>The guild's gold, 0 or more.</summary>
    public int Gold { get; private set; }

    /// <summary>Top of the infamy scale: 10 (owner statement 2026-12-30: "Infamy cap at 10."). The status bar draws this many pips.</summary>
    public const int InfamyMax = 10;

    /// <summary>
    /// The guild's infamy, 0 to <see cref="InfamyMax"/>. Starts at 0 (owner statement 2026-12-30, docs/features/infamy.md).
    /// Nothing changes it yet: the owner has not defined how it rises or falls (docs/notes/open-questions.md).
    /// </summary>
    public int Infamy { get; private set; }

    /// <summary>
    /// Changes infamy by <paramref name="delta"/> (negative lowers it), keeping it within 0 and <see cref="InfamyMax"/>.
    /// For future mechanics; no rule calls it yet. Raises <see cref="Changed"/> only when the value moved. Returns the new value.
    /// </summary>
    public int ChangeInfamy(int delta)
    {
        int next = (int)Math.Clamp((long)Infamy + delta, 0, InfamyMax);
        if (next == Infamy) return Infamy;
        Infamy = next;
        Changed?.Invoke();
        return Infamy;
    }

    /// <summary>
    /// The district of the guild's Headquarters, where every new character starts (owner 2026-12-30). Set by <see cref="WorldState.AddHolding"/> when
    /// the Headquarters is added; null until then. Kept when the Headquarters is later destroyed.
    /// </summary>
    public string? HomeDistrictId { get; private set; }

    /// <summary>Sets the home district and places every character who has no location yet there.</summary>
    internal void SetHome(string districtId)
    {
        HomeDistrictId = districtId;
        foreach (var m in _roster)
            if (m.Agent.LocationDistrictId == null) m.Agent.LocationDistrictId = districtId;
    }

    /// <summary>Everyone on the roster, in the order they joined.</summary>
    public IReadOnlyList<GuildMember> Roster => _roster;

    /// <summary>
    /// Set by the world: scales a character's wage by the guild's held "wages" perks (card "Perk engine B"), rounded down per character, at the
    /// moment it is asked for. Null (a guild outside a world) pays the plain wage.
    /// </summary>
    public Func<int, int>? WageScale { get; set; }

    /// <summary>A wage as this guild pays it now: <paramref name="baseWage"/> after the wages perks.</summary>
    public int ScaleWage(int baseWage) => WageScale?.Invoke(baseWage) ?? baseWage;

    /// <summary>What this guild pays the character at month end: <see cref="GuildMember.MonthlyWage"/> after the wages perks.</summary>
    public int WageOf(GuildMember member) => ScaleWage(member.MonthlyWage);

    /// <summary>Sum of every rostered character's monthly wage (after the wages perks): what the next month end asks for.</summary>
    public int TotalMonthlyWages => _roster.Sum(WageOf);

    /// <summary>Raised after gold or the roster changed.</summary>
    public event Action? Changed;

    /// <summary>
    /// True once the roster has become empty after the game started: the no-characters lose condition (owner statement
    /// 2026-12-29, docs/features/victory-and-rivals.md). This is the GameOver state; it never reverts. Checked after every
    /// roster removal. Wounded, imprisoned and busy characters still count. A guild created with an empty roster is NOT
    /// dissolved until a roster change empties it (chosen, owner may change).
    /// </summary>
    public bool IsDissolved { get; private set; }

    /// <summary>Raised once, right after the removal that emptied the roster (after <see cref="Changed"/>).</summary>
    public event Action? Dissolved;

    /// <summary>
    /// Raised after a character left the roster for good (dropped at month end, killed, removed by the DEBUG panel), before
    /// <see cref="Changed"/>. The mission runner takes the character off any running mission, and the world checks whether the
    /// guild still stands. Not raised when the whole roster is disbanded by an elimination (<see cref="Disband"/>).
    /// </summary>
    public event Action<GuildMember>? CharacterRemoved;

    /// <summary>
    /// Elimination (docs/features/victory-and-rivals.md): disbands every character at once and marks the guild dissolved (no
    /// hiring, no month end, missions dropped by the runner). Does nothing when it is already dissolved. Raises
    /// <see cref="Changed"/> and then <see cref="Dissolved"/>, once.
    /// </summary>
    internal void Disband()
    {
        if (IsDissolved) return;
        foreach (var m in _roster) m.Agent.LocationDistrictId = null;   // disbanded characters leave the district
        _roster.Clear();
        IsDissolved = true;
        Changed?.Invoke();
        Dissolved?.Invoke();
    }

    public GuildMember? Find(string id) => _roster.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// Hires <paramref name="candidate"/> under <paramref name="id"/> when gold covers the fee: the fee is deducted once and the
    /// character joins with the candidate's name, portrait, scores, wage and skills. Otherwise nothing changes and the
    /// result carries the exact shortfall.
    /// </summary>
    public HireResult TryHire(HireCandidate candidate, string id)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(id);
        if (IsDissolved) return new HireResult(HireOutcome.GameOver, 0, null);
        if (Find(id) != null) throw new ArgumentException($"Id '{id}' is already on the roster.", nameof(id));
        if (candidate.Fee > Gold) return new HireResult(HireOutcome.NotEnoughGold, candidate.Fee - Gold, null);

        Gold -= candidate.Fee;
        // A perk candidate (card "Perk engine B") joins at the level it was offered at (level 2 with a second skill); everyone else at level 1.
        var progress = candidate.Level == 1
            ? CharacterProgression.NewHire(candidate.Skills)
            : new CharacterProgression(candidate.Level, 0, 0, 0, 0, candidate.Skills);
        var member = new GuildMember(id, candidate.Name, candidate.PortraitId, candidate.Scores,
            progress, HomeDistrictId);   // hires start in the Headquarters district
        _roster.Add(member);
        Changed?.Invoke();
        return new HireResult(HireOutcome.Hired, 0, member);
    }

    /// <summary>Adds gold (a mission reward). Negative amounts are refused; use <see cref="Pay"/> to spend.</summary>
    public void AddGold(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Use Pay to spend gold.");
        if (amount == 0) return;
        Gold = checked(Gold + amount);
        Changed?.Invoke();
    }

    /// <summary>Deducts gold. Throws when the guild has less than <paramref name="amount"/>: gold never goes negative.</summary>
    public void Pay(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount > Gold) throw new InvalidOperationException($"Cannot pay {amount} with {Gold} gold.");
        if (amount == 0) return;
        Gold -= amount;
        Changed?.Invoke();
    }

    /// <summary>Removes a character from the roster. Returns false when the id is not on it.</summary>
    public bool RemoveCharacter(string id)
    {
        int i = _roster.FindIndex(m => m.Id == id);
        if (i < 0) return false;
        var removed = _roster[i];
        _roster.RemoveAt(i);
        removed.Agent.LocationDistrictId = null;   // a character who left the guild is in no district
        bool dissolve = _roster.Count == 0 && !IsDissolved;
        if (dissolve) IsDissolved = true;
        CharacterRemoved?.Invoke(removed);
        Changed?.Invoke();
        if (dissolve) Dissolved?.Invoke();
        return true;
    }

    void Add(GuildMember m)
    {
        ArgumentNullException.ThrowIfNull(m);
        if (Find(m.Id) != null) throw new ArgumentException($"Id '{m.Id}' is already on the roster.");
        if (m.Agent.LocationDistrictId == null) m.Agent.LocationDistrictId = HomeDistrictId;
        _roster.Add(m);
    }
}
