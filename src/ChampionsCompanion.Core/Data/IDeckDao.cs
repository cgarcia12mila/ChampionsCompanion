using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data;

/// <summary>Data access object (DAO) for decks. See <see cref="IHeroDao"/> for the idea behind it.</summary>
public interface IDeckDao
{
    /// <summary>Every deck, in no particular order (the pages sort them).</summary>
    IReadOnlyList<Deck> GetAll();

    /// <summary>Every deck that contains the card, ordered by name.</summary>
    IReadOnlyList<Deck> GetByCard(int cardId);

    /// <summary>Adds a new deck and assigns its Id. Sets DateCreation and DateUpdate to now.</summary>
    void Add(Deck deck);

    /// <summary>Saves changes to an existing deck (matched by Id). Sets DateUpdate to now.</summary>
    void Update(Deck deck);

    /// <summary>Deletes the deck and its slots.</summary>
    void Delete(int id);
}