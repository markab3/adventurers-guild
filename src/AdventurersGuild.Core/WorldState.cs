using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// MOCK-valued numbers the world needs. Core holds no defaults (none is a game rule); the caller supplies them
/// (<c>MockData</c> in the game project, a test-only instance in the unit tests).
/// </summary>
/// <param name="ControlThreshold">Control at or above which a district counts as territory (MOCK).</param>
/// <param name="ControlMax">Top of the control scale (MOCK).</param>
/// <param name="IntelMax">Highest intel level, the number of intel pips: 5, the owner's five levels (owner 2026-12-30; the earlier MOCK 6 is replaced, docs/features/intel-levels.md).</param>
/// <param name="IntelToKnowOwner">Intel level in a district needed to see who controls it (owner 2026-12-30: "Intel level 1: Who has control of a district").</param>
public sealed record WorldSettings(int ControlThreshold, int ControlMax, int IntelMax, int IntelToKnowOwner = 1);

/// <summary>Display identity of a guild: id, name and colour id (a hex colour string). Names and colours are MOCK.</summary>
public sealed record GuildDefinition(string Id, string Name, string ColorId);

/// <summary>
/// A holding of a guild: id, kind and district. A new game gives the headquarters only (owner: "a single holding ... called your
/// headquarters"); the Establish Storehouse and Establish Safehouse missions add the other two kinds (owner 2026-12-30).
/// </summary>
public sealed record Holding(string Id, string Kind, string Name, string DistrictId)
{
    public const string HeadquartersKind = "Headquarters";
    public const string HeadquartersName = "Headquarters";
    public const string StorehouseKind = "Storehouse";
    public const string SafehouseKind = "Safehouse";

    /// <summary>The id of a Storehouse or Safehouse in a district: one of each per district, so kind and district make it unique.</summary>
    public static string IdFor(string guildId, string kind, string districtId) => $"{guildId}_{kind.ToLowerInvariant()}_{districtId}";
}

/// <summary>Why a guild stopped standing: it had no characters left, or no holdings left (owner: "Lose when you have no characters OR no holdings").</summary>
public enum EliminationCause { NoCharacters, NoHoldings }

/// <summary>
/// What a rival guild is trying to achieve (owner statement 2026-12-30, docs/features/rival-ai.md). Assigned at New Game from
/// the seeded stream, uniform, repeats allowed. NEVER shown to the player. Only the Income strategy exists; Territory,
/// Domination and Influence use it as a placeholder (chosen, owner may change).
/// </summary>
public enum RivalGoal { Territory, Domination, Income, Influence }

/// <summary>
/// One guild in the world: the player's or a rival's. Characters, the districts it holds as territory and its
/// holdings. <see cref="State"/> carries gold and the roster: the player's is passed in; a rival gets its own
/// (<paramref name="startingGold"/>, the New Game starting gold). Rival wages and hiring are not modelled.
/// </summary>
public sealed class GuildRecord
{
    readonly List<string> _territories = new();
    readonly List<Holding> _holdings = new();

    public GuildRecord(GuildDefinition definition, bool isPlayer, IEnumerable<GuildMember> characters, GuildState? state = null,
        RivalGoal? goal = null, int startingGold = 0)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        IsPlayer = isPlayer;
        if (isPlayer && goal != null) throw new ArgumentException("The player has no goal.", nameof(goal));
        State = state ?? (isPlayer ? null : new GuildState(startingGold, characters));
        Goal = goal;
    }

    public GuildDefinition Definition { get; }
    public string Id => Definition.Id;
    public string Name => Definition.Name;
    public string ColorId => Definition.ColorId;
    public bool IsPlayer { get; }
    /// <summary>The guild's gold and roster (null only for a player record built without one).</summary>
    public GuildState? State { get; }
    /// <summary>The guild's gold (0 without a state).</summary>
    public int Gold => State?.Gold ?? 0;
    /// <summary>The guild's infamy, 0 to 10 (0 without a state). Rivals have it like the player (owner 2026-12-30); it has no other effect yet and is shown in the DEBUG panel only.</summary>
    public int Infamy => State?.Infamy ?? 0;
    /// <summary>
    /// A rival's goal; null for the player. HIDDEN from the player: no view model, card or message may show it (owner 2026-12-30:
    /// "Goal is not revealed to the player"); only the DEBUG panel and tests read it.
    /// </summary>
    public RivalGoal? Goal { get; internal set; }
    /// <summary>
    /// True for a rival with no characters left: it stops acting (chosen, owner may change); its territory stays as it is.
    /// Always false for the player, whose empty roster is the GameOver state (<see cref="GuildState.IsDissolved"/>).
    /// </summary>
    public bool IsEliminated => !IsPlayer && (Elimination != null || Characters.Count == 0);
    /// <summary>
    /// Why the guild was eliminated (<see cref="WorldState.Eliminate"/>), or null while it still stands. Set for ANY guild, the
    /// player included (unlike <see cref="IsEliminated"/>, which stays rival-only). Never reverts.
    /// </summary>
    public EliminationCause? Elimination { get; internal set; }
    /// <summary>True until the guild is eliminated: it has at least one character and one holding (docs/features/victory-and-rivals.md).</summary>
    public bool IsStanding => Elimination == null;
    /// <summary>The guild's characters (the live roster).</summary>
    public IReadOnlyList<GuildMember> Characters => State?.Roster ?? Array.Empty<GuildMember>();
    /// <summary>District ids this guild holds as territory.</summary>
    public IReadOnlyList<string> Territories => _territories;
    public IReadOnlyList<Holding> Holdings => _holdings;
    public Holding? Headquarters => _holdings.FirstOrDefault(h => h.Kind == Holding.HeadquartersKind);

    /// <summary>True when the guild has a holding of this kind in the district.</summary>
    public bool HasHolding(string kind, string districtId) => _holdings.Any(h => h.Kind == kind && h.DistrictId == districtId);

    internal void AddTerritory(string districtId) { if (!_territories.Contains(districtId)) _territories.Add(districtId); }
    internal void AddHolding(Holding h) => _holdings.Add(h);
    internal bool RemoveHolding(string holdingId) => _holdings.RemoveAll(h => h.Id == holdingId) > 0;
    internal void ClearHoldings() => _holdings.Clear();
    internal void ClearTerritories() => _territories.Clear();
}

/// <summary>What the player's intel lets them see of a district: one of <see cref="Known"/> or <see cref="Unknown"/>.</summary>
public abstract record DistrictVisibility
{
    private DistrictVisibility() { }

    /// <summary>
    /// The owner (a guild id, or null for nobody), the control value and how many game days old the information is
    /// (0 = current: your own territory, or a snapshot taken today).
    /// </summary>
    public sealed record Known(string? OwnerGuildId, int Control, int AgeDays) : DistrictVisibility;

    /// <summary>No information: the player has too little intel and no snapshot exists.</summary>
    public sealed record Unknown : DistrictVisibility;
}

/// <summary>The last information the player obtained about a district, and the game date it was taken.</summary>
public sealed record DistrictSnapshot(string? OwnerGuildId, int Control, GameDate TakenOn);

/// <summary>
/// The real state of the world: the district list (from the city data), every guild with its characters,
/// territories and holdings, each guild's control per district and the player's intel per district, plus the
/// snapshot store behind the intel visibility rule (docs/features/city-map.md, docs/features/new-game.md).
/// Plain C#, no Godot. Rivals act (<see cref="RivalPlanner"/>), so who holds a district changes during play; what the player
/// sees of it is decided by <see cref="VisibleDistrictInfo"/> from the TRUE holder (<see cref="HolderOf"/>) and the snapshot rules.
/// </summary>
public sealed class WorldState
{
    readonly Dictionary<string, GuildRecord> _guildsById = new(StringComparer.Ordinal);
    // district id -> guild id -> control. Absent means 0.
    readonly Dictionary<string, Dictionary<string, int>> _control = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _intel = new(StringComparer.Ordinal);
    // guild id -> district id -> the last information that guild obtained about the district.
    readonly Dictionary<string, Dictionary<string, DistrictSnapshot>> _snapshots = new(StringComparer.Ordinal);

    public WorldState(CityMap map, WorldSettings settings, IEnumerable<GuildRecord> guilds, int seed, GameDate today)
    {
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Seed = seed;
        Today = today;
        Guilds = guilds.ToList();
        foreach (var g in Guilds)
            if (!_guildsById.TryAdd(g.Id, g)) throw new ArgumentException($"Duplicate guild id '{g.Id}'.");
        if (Guilds.Count(g => g.IsPlayer) != 1) throw new ArgumentException("Exactly one guild must be the player's.");
        Player = Guilds.First(g => g.IsPlayer);
        Events = new EventLog();
        Notifier = new RivalOperationNotifier(this);
        Inventory = new StorehouseInventory(this);
        Contacts = new SupplierContacts(this);
        // The player's notices go to the Events log (rivals' stay in the notifier's feed, information for the planner).
        Notifier.Raised += e =>
        {
            if (e.RecipientGuildId == Player.Id) Events.Add(new EventEntry(e.On, e.Text, e.DistrictId, e.Kind));
        };
        // Standing is checked right after every roster change of every guild (a mission result, a month-end drop, a killed character).
        foreach (var g in Guilds)
        {
            var guild = g;
            // The wages perk (card "Perk engine B"): the guild's wage total is scaled by the districts it holds AT THE MOMENT the wage is asked for.
            if (g.State != null) g.State.WageScale = baseWage => Perks.ScaleWage(this, guild.Id, baseWage);
            if (g.State != null) g.State.CharacterRemoved += _ => Check(guild, EliminationCause.NoCharacters);
        }
    }

    // ---- Standing, elimination, game over (docs/features/victory-and-rivals.md) ----

    readonly List<GuildRecord> _pending = new();
    int _settleDepth;

    /// <summary>True once <see cref="GameState"/> has ended the game (a win or the player's loss): nothing more is processed.</summary>
    public bool IsOver { get; internal set; }

    /// <summary>The guilds that still stand, in guild list order.</summary>
    public IEnumerable<GuildRecord> StandingGuilds => Guilds.Where(g => g.IsStanding);

    /// <summary>Raised once for each guild eliminated, after its characters, holdings and control are gone.</summary>
    public event Action<GuildRecord, EliminationCause>? GuildEliminated;

    /// <summary>Raised after a run of eliminations has been fully processed (once for a simultaneous batch). <see cref="GameState"/> decides the outcome here.</summary>
    public event Action? StandingSettled;

    /// <summary>
    /// Opens a scope in which standing checks are collected and processed together when the scope is disposed: guilds that fall in
    /// the same mission result fall at the same instant, the player's first (the tie rule: the player's elimination is processed
    /// first). Scopes nest; the outermost one settles.
    /// </summary>
    public IDisposable BeginSettle()
    {
        _settleDepth++;
        return new SettleScope(this);
    }

    sealed class SettleScope : IDisposable
    {
        WorldState? _world;
        public SettleScope(WorldState w) => _world = w;
        public void Dispose()
        {
            var w = _world;
            if (w == null) return;
            _world = null;
            if (--w._settleDepth == 0) w.Settle();
        }
    }

    /// <summary>
    /// Looks at one guild: when it has no characters or no holdings it is eliminated (at once, or at the end of the open
    /// <see cref="BeginSettle"/> scope). Idempotent; does nothing for a guild already eliminated. The automatic checks look only at what
    /// just changed (a removed character: the roster; a destroyed holding: the holdings), so a guild built without holdings is not
    /// eliminated by losing a character (chosen; the same as a guild built with an empty roster, which is not dissolved at the start).
    /// </summary>
    public void CheckStanding(GuildRecord guild)
    {
        Check(guild, EliminationCause.NoCharacters);
        Check(guild, EliminationCause.NoHoldings);
    }

    void Check(GuildRecord guild, EliminationCause cause)
    {
        ArgumentNullException.ThrowIfNull(guild);
        if (guild.Elimination != null || guild.State == null) return;
        bool empty = cause == EliminationCause.NoCharacters ? guild.Characters.Count == 0 : guild.Holdings.Count == 0;
        if (!empty) return;
        _forced.TryAdd(guild, cause);
        if (!_pending.Contains(guild)) _pending.Add(guild);
        if (_settleDepth == 0) Settle();
    }

    void Settle()
    {
        bool any = false;
        // Guild list order, the player first (tie rule); eliminations never create new ones, but a handler might: loop until empty.
        while (_pending.Count > 0)
        {
            var next = Guilds.FirstOrDefault(g => g.IsPlayer && _pending.Contains(g)) ?? Guilds.First(g => _pending.Contains(g));
            _pending.Remove(next);
            if (next.Elimination != null) continue;
            var cause = _forced.TryGetValue(next, out var c) ? c : EliminationCause.NoCharacters;
            _forced.Remove(next);
            Apply(next, cause);
            any = true;
        }
        if (any) StandingSettled?.Invoke();
    }

    readonly Dictionary<GuildRecord, EliminationCause> _forced = new();

    /// <summary>
    /// Eliminates a guild now, or at the end of the open <see cref="BeginSettle"/> scope (idempotent): it stops acting, its remaining
    /// characters are disbanded, its holdings removed and its control in every district zeroed (the districts become neutral and its
    /// territory list is emptied). It never returns. Raises <see cref="GuildEliminated"/>. Normally reached through
    /// <see cref="CheckStanding"/>; public for tests and the DEBUG panel.
    /// </summary>
    public void Eliminate(GuildRecord guild, EliminationCause cause)
    {
        ArgumentNullException.ThrowIfNull(guild);
        if (guild.Elimination != null) return;
        _forced.TryAdd(guild, cause);
        if (!_pending.Contains(guild)) _pending.Add(guild);
        if (_settleDepth == 0) Settle();
    }

    void Apply(GuildRecord guild, EliminationCause cause)
    {
        guild.Elimination = cause;
        foreach (var d in _control.Values)
            if (d.TryGetValue(guild.Id, out var v) && v != 0) d[guild.Id] = 0;
        guild.ClearTerritories();
        foreach (var lost in guild.Holdings.ToList()) HoldingLost?.Invoke(guild, lost);
        guild.ClearHoldings();
        guild.State?.Disband();
        GuildEliminated?.Invoke(guild, cause);
    }

    /// <summary>Destroys one holding of a guild (a successful Root Out Enemy Holding): it is removed from its guild, which is eliminated at once when it was the last. False when the guild or holding does not exist.</summary>
    public bool DestroyHolding(string guildId, string holdingId)
    {
        var guild = FindGuild(guildId);
        var lost = guild?.Holdings.FirstOrDefault(h => h.Id == holdingId);
        if (guild == null || lost == null || !guild.RemoveHolding(holdingId)) return false;
        HoldingLost?.Invoke(guild, lost);
        Check(guild, EliminationCause.NoHoldings);
        return true;
    }

    /// <summary>Raised when a holding leaves its guild (destroyed, or removed by the guild's elimination), once it is gone from the guild. A Storehouse's items go with it.</summary>
    public event Action<GuildRecord, Holding>? HoldingLost;

    /// <summary>What the guilds hold in their Storehouses (docs/features/guild-assets.md).</summary>
    public StorehouseInventory Inventory { get; }

    /// <summary>The guilds' supplier contacts (docs/features/guild-assets.md).</summary>
    public SupplierContacts Contacts { get; }

    /// <summary>The Events log: the player's rival operation notices and loss notices, the last 100 (docs/features/intel-levels.md).</summary>
    public EventLog Events { get; }

    /// <summary>Raises the rival operation notices when a mission completes (<see cref="MissionRunner"/> calls it); rivals' notices are kept in its feeds.</summary>
    public RivalOperationNotifier Notifier { get; }

    readonly Dictionary<string, MissionRunner> _runners = new(StringComparer.Ordinal);

    /// <summary>Called by a <see cref="MissionRunner"/> that runs missions for a guild of this world: its running missions become visible at intel 5. The latest runner of a guild replaces the earlier one.</summary>
    internal void RegisterRunner(MissionRunner runner)
    {
        if (runner.GuildId is { } id && FindGuild(id) != null) _runners[id] = runner;
    }

    /// <summary>The runner of a guild's missions, or null when none is attached.</summary>
    public MissionRunner? RunnerOf(string guildId) => _runners.TryGetValue(guildId, out var r) ? r : null;

    public CityMap Map { get; }

    /// <summary>
    /// The district perks that act on the GUILD rather than on one mission: wages, the level-up fee, the monthly hire list and free notices
    /// (card "Perk engine B"). A mission runner reads its own <see cref="MissionRunner.Perks"/> for mission costs, recovery and chances; the
    /// shipped table is the default for both. Tests may set <see cref="DistrictPerkTable.None"/>.
    /// </summary>
    public DistrictPerkTable Perks { get; set; } = DistrictPerkTable.Default;

    public WorldSettings Settings { get; }
    /// <summary>The seed this world was generated from (shown in the DEBUG panel by the UI card).</summary>
    public int Seed { get; }
    /// <summary>The current game date as last told to the world (<see cref="RefreshSnapshots"/>).</summary>
    public GameDate Today { get; private set; }
    public IReadOnlyList<District> Districts => Map.Districts;
    public IReadOnlyList<GuildRecord> Guilds { get; }
    public GuildRecord Player { get; }
    public IEnumerable<GuildRecord> Rivals => Guilds.Where(g => !g.IsPlayer);

    public GuildRecord? FindGuild(string? id) => id != null && _guildsById.TryGetValue(id, out var g) ? g : null;

    District Require(string districtId) =>
        Map.Find(districtId) ?? throw new ArgumentException($"Unknown district '{districtId}'.", nameof(districtId));

    // ---- Control and territory ----

    /// <summary>The control a guild has in a district (0 when none).</summary>
    public int ControlOf(string guildId, string districtId) =>
        _control.TryGetValue(districtId, out var m) && m.TryGetValue(guildId, out var v) ? v : 0;

    public void SetControl(string guildId, string districtId, int control)
    {
        Require(districtId);
        if (!_guildsById.ContainsKey(guildId)) throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        if (!_control.TryGetValue(districtId, out var m)) _control[districtId] = m = new Dictionary<string, int>(StringComparer.Ordinal);
        m[guildId] = Math.Clamp(control, 0, Settings.ControlMax);
    }

    /// <summary>Lowers the player's control in a district by <paramref name="amount"/> (never below 0): a failed mission's control loss.</summary>
    public void LoseControl(string districtId, int amount)
    {
        if (amount <= 0) return;
        ChangeControl(Player.Id, districtId, -amount);
    }

    /// <summary>
    /// Changes a guild's control in a district and returns the change actually applied to that guild (chosen, owner may change).
    /// A negative delta lowers only that guild's control, floor 0 (a failed mission's Fight Broke Out loss). A positive delta
    /// raises it, capped so it never passes <see cref="WorldSettings.ControlMax"/>; the gain is taken from the OTHER guilds'
    /// control in the district (zero-sum), highest first (equal values: guild list order), floor 0 each. When the others hold
    /// less than the gain, the rest comes from unclaimed control, so a district's total never exceeds the scale maximum.
    /// </summary>
    public int ChangeControl(string guildId, string districtId, int delta)
    {
        Require(districtId);
        if (!_guildsById.ContainsKey(guildId)) throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        int own = ControlOf(guildId, districtId);
        if (delta == 0) return 0;
        if (delta < 0)
        {
            int lowered = (int)Math.Max(0L, (long)own + delta);
            SetControl(guildId, districtId, lowered);
            return lowered - own;
        }
        int gain = Math.Min(delta, Math.Max(0, Settings.ControlMax - own));
        if (gain == 0) return 0;
        int toTake = gain;
        foreach (var other in Guilds.Where(g => g.Id != guildId).OrderByDescending(g => ControlOf(g.Id, districtId)).ToList())
        {
            if (toTake == 0) break;
            int theirs = ControlOf(other.Id, districtId);
            int take = Math.Min(toTake, theirs);
            if (take <= 0) continue;
            SetControl(other.Id, districtId, theirs - take);
            toTake -= take;
        }
        SetControl(guildId, districtId, own + gain);
        return gain;
    }

    /// <summary>
    /// The guild that holds the district: the one with the highest control, when that control is at or above
    /// <see cref="WorldSettings.ControlThreshold"/> and no other guild has the same highest value (a tie holds nobody; chosen,
    /// owner may change). Null when nobody does. Derived from control alone, unlike <see cref="OwnerOf"/> (the starting territory).
    /// </summary>
    public GuildRecord? HolderOf(string districtId)
    {
        Require(districtId);
        int best = 0;
        GuildRecord? holder = null;
        bool tie = false;
        foreach (var g in Guilds)
        {
            int c = ControlOf(g.Id, districtId);
            if (c > best) { best = c; holder = g; tie = false; }
            else if (c == best && holder != null) tie = true;
        }
        return holder != null && !tie && best >= Settings.ControlThreshold ? holder : null;
    }

    /// <summary>Gives a guild a district as territory with a starting control value. Throws when another guild already holds it.</summary>
    public void GrantTerritory(string guildId, string districtId, int control)
    {
        Require(districtId);
        var owner = OwnerOf(districtId);
        if (owner != null && owner.Id != guildId) throw new InvalidOperationException($"District '{districtId}' already belongs to {owner.Name}.");
        var g = FindGuild(guildId) ?? throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        g.AddTerritory(districtId);
        SetControl(guildId, districtId, control);
    }

    /// <summary>Adds a holding to a guild (the headquarters at the start).</summary>
    public void AddHolding(string guildId, Holding holding)
    {
        Require(holding.DistrictId);
        var guild = FindGuild(guildId) ?? throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        guild.AddHolding(holding);
        // The Headquarters district is where the guild's characters start (owner 2026-12-30), and where later hires join.
        if (holding.Kind == Holding.HeadquartersKind && guild.State is { } state && state.HomeDistrictId == null) state.SetHome(holding.DistrictId);
    }

    /// <summary>The guild holding the district as territory, or null. At most one guild ever does.</summary>
    public GuildRecord? OwnerOf(string districtId) => Guilds.FirstOrDefault(g => g.Territories.Contains(districtId));

    /// <summary>The true control of a district: the holder's control (<see cref="HolderOf"/>), else the highest control any guild has (0 when none).</summary>
    public int ShownControl(string districtId)
    {
        var owner = HolderOf(districtId);
        if (owner != null) return ControlOf(owner.Id, districtId);
        return Guilds.Select(g => ControlOf(g.Id, districtId)).DefaultIfEmpty(0).Max();
    }

    // ---- Intel and snapshots ----

    /// <summary>The player's intel level in a district, 0..<see cref="WorldSettings.IntelMax"/>.</summary>
    public int IntelOf(string districtId) => _intel.TryGetValue(districtId, out var v) ? v : 0;

    readonly Dictionary<string, Dictionary<string, int>> _rivalIntel = new(StringComparer.Ordinal);

    /// <summary>
    /// A guild's intel in a district: the player's is <see cref="IntelOf(string)"/>; a rival's starts at 0 everywhere and a
    /// successful Gather Intel by that rival raises it by 1 (owner 2026-12-30: rivals "should not know the whole map"). What a guild
    /// knows at its level is <see cref="IntelViewOf"/>; targeting (<see cref="MissionTargets"/>) and the notifier read it.
    /// </summary>
    public int IntelOf(string guildId, string districtId)
    {
        if (guildId == Player.Id) return IntelOf(districtId);
        return _rivalIntel.TryGetValue(guildId, out var m) && m.TryGetValue(districtId, out var v) ? v : 0;
    }

    /// <summary>Sets a guild's intel in a district directly (clamped 0..<see cref="WorldSettings.IntelMax"/>); no snapshot is taken.</summary>
    public void SetIntel(string guildId, string districtId, int intel)
    {
        Require(districtId);
        if (!_guildsById.ContainsKey(guildId)) throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        if (guildId == Player.Id) { SetIntel(districtId, intel); return; }
        if (!_rivalIntel.TryGetValue(guildId, out var m)) _rivalIntel[guildId] = m = new Dictionary<string, int>(StringComparer.Ordinal);
        m[districtId] = Math.Clamp(intel, 0, Settings.IntelMax);
    }

    /// <summary>Raises a guild's intel in a district by <paramref name="amount"/> (capped). The player's goes through <see cref="RaiseIntel(string,int,GameDate)"/> (snapshot included). Returns the new level.</summary>
    public int RaiseIntel(string guildId, string districtId, int amount, GameDate today)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (guildId == Player.Id) return RaiseIntel(districtId, amount, today);
        SetIntel(guildId, districtId, IntelOf(guildId, districtId) + amount);
        if (today.DaysSinceStart > Today.DaysSinceStart) Today = today;
        if (IntelOf(guildId, districtId) >= Settings.IntelToKnowOwner) TakeSnapshot(guildId, districtId, today);
        return IntelOf(guildId, districtId);
    }

    /// <summary>Sets intel directly (tests, future features). No snapshot is taken; see <see cref="RaiseIntel(string,int,GameDate)"/>.</summary>
    public void SetIntel(string districtId, int intel)
    {
        Require(districtId);
        _intel[districtId] = Math.Clamp(intel, 0, Settings.IntelMax);
    }

    /// <summary>
    /// Raises the player's intel in a district by <paramref name="amount"/>, capped at <see cref="WorldSettings.IntelMax"/>
    /// (a successful Gather Intel mission raises it by 1). Once intel reaches the revealing level the snapshot is taken on
    /// the spot, dated <paramref name="today"/>. Returns the new level.
    /// </summary>
    public int RaiseIntel(string districtId, int amount, GameDate today)
    {
        Require(districtId);
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (today.DaysSinceStart > Today.DaysSinceStart) Today = today;
        SetIntel(districtId, IntelOf(districtId) + amount);
        if (IntelOf(districtId) >= Settings.IntelToKnowOwner) TakeSnapshot(districtId, today);
        return IntelOf(districtId);
    }

    /// <summary>
    /// Lowers the player's intel in a district by <paramref name="amount"/>, never below 0 (owner 2026-12-29: enemy guilds can
    /// disrupt your intel by performing particular missions). Nothing calls this yet: which missions, how much and when are
    /// not defined. Snapshots are kept; with intel below the revealing level the district shows Unknown again.
    /// Returns the new level. Throws for a negative amount.
    /// </summary>
    public int LowerIntel(string districtId, int amount)
    {
        Require(districtId);
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        SetIntel(districtId, IntelOf(districtId) - amount);
        return IntelOf(districtId);
    }

    /// <summary>The stored snapshot of the player for a district, or null when none has been taken.</summary>
    public DistrictSnapshot? SnapshotOf(string districtId) => SnapshotOf(Player.Id, districtId);

    /// <summary>The stored snapshot of a guild (the player or a rival) for a district, or null when it has taken none.</summary>
    public DistrictSnapshot? SnapshotOf(string guildId, string districtId) =>
        _snapshots.TryGetValue(guildId, out var m) && m.TryGetValue(districtId, out var s) ? s : null;

    void TakeSnapshot(string districtId, GameDate on) => TakeSnapshot(Player.Id, districtId, on);

    void TakeSnapshot(string guildId, string districtId, GameDate on)
    {
        if (!_snapshots.TryGetValue(guildId, out var m)) _snapshots[guildId] = m = new Dictionary<string, DistrictSnapshot>(StringComparer.Ordinal);
        m[districtId] = new DistrictSnapshot(HolderOf(districtId)?.Id, ShownControl(districtId), on);
    }

    /// <summary>
    /// Called on each game day (hook up with <see cref="Attach"/>): records the date and refreshes the snapshot of every
    /// district where a guild's intel is at the revealing level or more (the player's and each rival's own). Districts with less intel keep
    /// what they had (nothing, since intel does not decay in this version).
    /// </summary>
    public void RefreshSnapshots(GameDate today)
    {
        Today = today;
        foreach (var d in Map.Districts)
            if (IntelOf(d.Id) >= Settings.IntelToKnowOwner) TakeSnapshot(d.Id, today);
        foreach (var m in _rivalIntel)
            foreach (var kv in m.Value)
                if (kv.Value >= Settings.IntelToKnowOwner) TakeSnapshot(m.Key, kv.Key, today);
    }

    /// <summary>Subscribes <see cref="RefreshSnapshots"/> to the clock's DayAdvanced notification.</summary>
    public void Attach(GameClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        clock.DayAdvanced += RefreshSnapshots;
    }

    /// <summary>
    /// What the player may see of a district (card "Rival debug view", chosen, owner may change). Rivals change control during play,
    /// so this reads the TRUE holder (<see cref="HolderOf"/>), never the start territory:
    /// a district the player holds is always known and current; otherwise it is known when the player's intel there is at the
    /// revealing level and a snapshot exists, shown with the snapshot's age, and the snapshot can differ from the true holder (a rival
    /// took the district after the snapshot); else Unknown. When the player has just lost a district it held, the player knows:
    /// with intel there it shows the current holder and control (age 0, not the old "yours" snapshot), without intel it is Unknown.
    /// Pure: reads the world, changes nothing.
    /// </summary>
    public static DistrictVisibility VisibleDistrictInfo(WorldState world, District district)
    {
        ArgumentNullException.ThrowIfNull(world);
        return VisibleDistrictInfo(world, world.Player.Id, district);
    }

    /// <summary>
    /// The same rule for any guild (the player or a rival): a district the guild holds is always known and current; otherwise it is known when the
    /// guild's own intel there is at the revealing level and the guild has a snapshot of it, with the snapshot's age; else Unknown.
    /// </summary>
    public static DistrictVisibility VisibleDistrictInfo(WorldState world, string guildId, District district)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(guildId);
        ArgumentNullException.ThrowIfNull(district);
        var holder = world.HolderOf(district.Id);
        if (holder != null && holder.Id == guildId)
            return new DistrictVisibility.Known(holder.Id, world.ControlOf(holder.Id, district.Id), 0);
        if (world.IntelOf(guildId, district.Id) >= world.Settings.IntelToKnowOwner && world.SnapshotOf(guildId, district.Id) is { } s)
        {
            if (s.OwnerGuildId == guildId)
                return new DistrictVisibility.Known(holder?.Id, world.ShownControl(district.Id), 0);
            return new DistrictVisibility.Known(s.OwnerGuildId, s.Control, Math.Max(0, world.Today.DaysSinceStart - s.TakenOn.DaysSinceStart));
        }
        return new DistrictVisibility.Unknown();
    }

    /// <summary>
    /// What a guild knows of a district at its intel level there (owner 2026-12-30, <see cref="IntelLevel"/>): level 1 the controlling guild (the
    /// owner and last-known snapshot rule, <see cref="VisibleDistrictInfo(WorldState, string, District)"/>), levels 2 to 4 how much a notice reveals
    /// (<see cref="NoticeDetail"/>), and at level 5 the other standing guilds' holdings, the characters of other guilds located in the district and the missions
    /// of other guilds running there. Each level includes the lower. Works for any guild. Pure: reads the world, changes nothing. Throws for an unknown guild or district.
    /// </summary>
    public IntelView IntelViewOf(string guildId, string districtId)
    {
        var me = FindGuild(guildId) ?? throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        var district = Require(districtId);
        int level = IntelOf(guildId, districtId);
        var owner = VisibleDistrictInfo(this, guildId, district);
        var holdings = new List<VisibleHolding>();
        var characters = new List<VisibleCharacter>();
        var missions = new List<VisibleMission>();
        if (level >= IntelLevel.Everything)
        {
            foreach (var g in Guilds)
            {
                if (g.Id == me.Id || !g.IsStanding) continue;
                foreach (var h in g.Holdings)
                    if (h.DistrictId == districtId) holdings.Add(new VisibleHolding(g.Id, h));
                foreach (var c in g.Characters)
                    if (c.LocationDistrictId == districtId) characters.Add(new VisibleCharacter(g.Id, c.Id, c.Name, c.PortraitId));
                if (_runners.TryGetValue(g.Id, out var runner))
                    foreach (var a in runner.Active)
                        if (a.District.Id == districtId) missions.Add(new VisibleMission(g.Id, a.Mission.Id, a.Mission.Name, a.StartDate, a.FinishDate));
            }
        }
        return new IntelView(guildId, districtId, level, owner, IntelView.DetailFor(level), holdings, characters, missions);
    }
}
