using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="IDeckDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryDeckDao : IDeckDao
{
    private readonly InMemoryDataStore _store;

    public InMemoryDeckDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryDeckDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Deck> GetByCard(int cardId) =>
        _store.Decks
            .Where(d => d.Slots.Any(s => s.CardId == cardId))
            .OrderBy(d => d.Name)
            .ToList();

    // TODO: implement the other methods of IDeckDao over _store.Decks.
}