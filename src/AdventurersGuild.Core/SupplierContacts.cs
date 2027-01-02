using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// A guild's supplier contact in one district (owner 2026-12-29: "a supplier contact for certain types of items"). It belongs to the guild that
/// made it. <see cref="ItemKinds"/> are 1 or 2 contraband item ids the supplier deals in, chosen at creation from the district's stock list.
/// </summary>
public sealed record SupplierContact(string Id, string GuildId, string DistrictId, IReadOnlyList<string> ItemKinds, GameDate CreatedDate)
{
    public static string IdFor(string guildId, string districtId) => $"{guildId}_contact_{districtId}";
}

public enum ContactOutcome { Created, AlreadyKnown, NoSupplier }

/// <summary>Result of <see cref="SupplierContacts.MakeContact"/>. <see cref="Contact"/> is the new one, or the existing one for "Already known".</summary>
public sealed record ContactResult(ContactOutcome Outcome, SupplierContact? Contact)
{
    public bool Created => Outcome == ContactOutcome.Created;

    /// <summary>Text for a result card: "Already known" for a second success in a district, "No supplier here" for a district with no stock.</summary>
    public string Text => Outcome switch
    {
        ContactOutcome.AlreadyKnown => SupplierContacts.AlreadyKnownText,
        ContactOutcome.NoSupplier => SupplierContacts.NoSupplierText,
        _ => "New supplier contact",
    };
}

/// <summary>
/// The supplier contacts of every guild (chosen design, owner may change; docs/features/guild-assets.md). A guild may hold several contacts and
/// at most one per district: a second success in the same district adds no contact and no item kind ("Already known"). The item kinds are drawn
/// with the seeded <see cref="Random"/> the caller passes, so the same seed gives the same contact. Only districts with a stock list
/// (<see cref="DistrictStock"/>) have a supplier. Not wired to any mission yet (the next card); rivals do not run it in this work.
/// </summary>
public sealed class SupplierContacts
{
    public const string AlreadyKnownText = "Already known";
    public const string NoSupplierText = "No supplier here";
    /// <summary>Most item kinds one contact deals in (chosen: 1 to 2).</summary>
    public const int MaxItemKinds = 2;

    readonly WorldState _world;
    readonly List<SupplierContact> _contacts = new();

    public SupplierContacts(WorldState world, DistrictStock? stock = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        Stock = stock ?? DistrictStock.Default;
    }

    public DistrictStock Stock { get; }

    /// <summary>Raised after a contact was made.</summary>
    public event Action? Changed;

    /// <summary>Every contact of the guild, in the order they were made.</summary>
    public IReadOnlyList<SupplierContact> ContactsOf(string guildId) => _contacts.Where(c => c.GuildId == guildId).ToList();

    public SupplierContact? Find(string guildId, string districtId) => _contacts.FirstOrDefault(c => c.GuildId == guildId && c.DistrictId == districtId);

    public bool HasContact(string guildId, string districtId) => Find(guildId, districtId) != null;

    /// <summary>The guild's contacts that deal in the item.</summary>
    public IReadOnlyList<SupplierContact> DealingIn(string guildId, string itemId) => ContactsOf(guildId).Where(c => c.ItemKinds.Contains(itemId)).ToList();

    /// <summary>
    /// A successful Make Contact in a district. Creates the guild's contact there (1 or 2 item ids drawn from the district's stock with
    /// <paramref name="rng"/>, dated today) or, when the guild already has one, changes nothing and answers <see cref="ContactOutcome.AlreadyKnown"/>.
    /// A district with no stock list answers <see cref="ContactOutcome.NoSupplier"/>.
    /// </summary>
    public ContactResult MakeContact(string guildId, string districtId, Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        if (_world.FindGuild(guildId) == null) throw new ArgumentException($"Unknown guild '{guildId}'.", nameof(guildId));
        var existing = Find(guildId, districtId);
        if (existing != null) return new ContactResult(ContactOutcome.AlreadyKnown, existing);
        var stock = Stock.For(districtId).ToList();
        if (stock.Count == 0) return new ContactResult(ContactOutcome.NoSupplier, null);

        int count = rng.Next(1, Math.Min(MaxItemKinds, stock.Count) + 1);
        var chosen = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int pick = rng.Next(stock.Count);
            chosen.Add(stock[pick]);
            stock.RemoveAt(pick);
        }
        var contact = new SupplierContact(SupplierContact.IdFor(guildId, districtId), guildId, districtId, chosen, _world.Today);
        _contacts.Add(contact);
        Changed?.Invoke();
        return new ContactResult(ContactOutcome.Created, contact);
    }
}
