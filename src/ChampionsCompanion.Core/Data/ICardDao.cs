using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data;

/// <summary>
/// Data access object (DAO) for cards. The pages only know this interface: Phase 1 uses
/// <c>InMemoryCardDao</c>, Phase 2 an Entity Framework implementation, and nothing else in the app changes.
/// </summary>
public interface ICardDao
{
    /// <summary>
    /// Every player card (requirements C.0), with <see cref="Card.Type"/>, <see cref="Card.Aspect"/>,
    /// <see cref="Card.Pack"/> and <see cref="Card.Hero"/> loaded, ordered by code.
    /// </summary>
    IReadOnlyList<Card> GetAll();

    /// <summary>The card with this id, or null.</summary>
    Card? GetById(int id);

    /// <summary>Copies the editable fields of <paramref name="card"/> onto the stored card with the same id.</summary>
    void Update(Card card);

    /// <summary>Deletes a user-created card (C.4) and removes it from every deck. Does nothing for other cards.</summary>
    void Delete(int id);

    /// <summary>Creates a card with the fields of <paramref name="card"/> and inserts it in the data store.</summary>
    public Card Add(Card card);

    public Card? GetByCode(string code);
}