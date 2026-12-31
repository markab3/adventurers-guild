using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core;

/// <summary>What an <see cref="EventEntry"/> is about.</summary>
public enum EventKind
{
    /// <summary>A rival operation completed in a district where the player has intel 2 or more.</summary>
    RivalOperation,
    /// <summary>A rival mission failed (who, what, where; at any intel level).</summary>
    RivalFailure,
    /// <summary>A rival destroyed one of the player's holdings.</summary>
    HoldingLost,
    /// <summary>A rival killed one of the player's characters.</summary>
    CharacterLost,
}

/// <summary>
/// One line of the Events log: the game date, the text, the district it is about (null when none) and its kind. <see cref="CardText"/> is the
/// short sentence the stone loss card shows for a loss notice ("Your Safehouse in Docks was destroyed"; chosen, owner may change); null for other kinds.
/// </summary>
public sealed record EventEntry(GameDate Date, string Text, string? DistrictId, EventKind Kind, string? CardText = null);

/// <summary>
/// The Events log (docs/features/intel-levels.md, chosen, owner may change): a ring buffer of the last <see cref="DefaultCapacity"/> entries; when full,
/// the oldest entry is dropped for each new one. Fed with the player's rival operation notices and loss notices only (the player's own mission results
/// have result cards). Plain C#: the toast and any log screen belong to the UI card.
/// </summary>
public sealed class EventLog
{
    /// <summary>Entries kept (100).</summary>
    public const int DefaultCapacity = 100;

    readonly EventEntry[] _ring;
    int _head;    // index of the oldest entry
    int _count;

    public EventLog(int capacity = DefaultCapacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
        _ring = new EventEntry[capacity];
    }

    public int Capacity => _ring.Length;
    public int Count => _count;

    /// <summary>Total entries ever added, including those the ring has dropped.</summary>
    public long TotalAdded { get; private set; }

    /// <summary>Raised after each entry is added (the UI shows a short toast).</summary>
    public event Action<EventEntry>? Added;

    public void Add(EventEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (_count < _ring.Length) _ring[(_head + _count++) % _ring.Length] = entry;
        else { _ring[_head] = entry; _head = (_head + 1) % _ring.Length; }
        TotalAdded++;
        Added?.Invoke(entry);
    }

    /// <summary>The entries, oldest first (a copy).</summary>
    public IReadOnlyList<EventEntry> Entries
    {
        get
        {
            var list = new List<EventEntry>(_count);
            for (int i = 0; i < _count; i++) list.Add(_ring[(_head + i) % _ring.Length]);
            return list;
        }
    }

    /// <summary>The newest entry, or null when the log is empty.</summary>
    public EventEntry? Latest => _count == 0 ? null : _ring[(_head + _count - 1) % _ring.Length];
}
