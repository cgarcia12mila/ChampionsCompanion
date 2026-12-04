using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="IDeckDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryDeckDao : IDeckDao
{
    private readonly InMemoryDataStore _store;

    public InMemoryDeckDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryDeckDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Deck> GetAll() =>
        _store.Decks
            .OrderByDescending(d => d.DateUpdate)
            .ToList();

    public IReadOnlyList<Deck> GetByCard(int cardId) =>
        _store.Decks
            .Where(d => d.Slots.Any(s => s.CardId == cardId))
            .OrderBy(d => d.Name)
            .ToList();

    public void Add(Deck deck)
    {
        var now = DateTime.Now;
        deck.Id = _store.NextDeckId();
        deck.DateCreation = now;
        deck.DateUpdate = now;

        _store.Decks.Add(deck);
        AssignSlotIds(deck);
        _store.Link();
    }

    public void Update(Deck deck)
    {
        var index = _store.Decks.FindIndex(d => d.Id == deck.Id);
        if (index < 0)
            throw new InvalidOperationException($"Deck {deck.Id} does not exist.");

        deck.DateUpdate = DateTime.Now;
        _store.Decks[index] = deck;
        AssignSlotIds(deck);
        _store.Link();
    }

    public void Delete(int id)
    {
        if (_store.Decks.RemoveAll(d => d.Id == id) == 0)
            return;

        _store.Link();
    }

    private void AssignSlotIds(Deck deck)
    {
        foreach (var slot in deck.Slots)
        {
            if (slot.Card == null)
                throw new InvalidOperationException($"Slot in deck '{deck.Name}' has no card.");

            if (slot.Id == 0)
                slot.Id = _store.NextDeckSlotId();

            slot.CardId = slot.Card.Id;
        }
    }
}