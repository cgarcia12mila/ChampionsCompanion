using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data;

/// <summary>Data access object (DAO) for decks. See <see cref="IHeroDao"/> for the idea behind it.</summary>
/// <remarks>TODO: add the methods your deck pages need, and implement them in <c>InMemoryDeckDao</c>.</remarks>
public interface IDeckDao
{
    /// <summary>Every deck that contains the card, ordered by name.</summary>
    IReadOnlyList<Deck> GetByCard(int cardId);
}