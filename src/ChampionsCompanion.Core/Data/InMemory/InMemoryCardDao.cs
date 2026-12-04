using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="ICardDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryCardDao : ICardDao
{
    private static readonly Func<Card, bool> IsPlayerCard = CardQueries.IsPlayerCard.Compile();

    private readonly InMemoryDataStore _store;

    public InMemoryCardDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryCardDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Card> GetAll() =>
        _store.Cards.Where(IsPlayerCard).OrderBy(c => c.Code).ToList();

    public Card? GetById(int id) => _store.Cards.FirstOrDefault(c => c.Id == id);

    public void Update(Card card)
    {
        var target = _store.Cards.First(c => c.Id == card.Id);

        target.Title = card.Title;
        target.Subtitle = card.Subtitle;
        target.PackId = card.PackId;
        target.TypeId = card.TypeId;
        target.AspectId = card.AspectId;
        target.HeroId = card.HeroId;

        target.Cost = card.Cost;
        target.ResourceEnergy = card.ResourceEnergy;
        target.ResourcePhysical = card.ResourcePhysical;
        target.ResourceMental = card.ResourceMental;
        target.ResourceWild = card.ResourceWild;

        target.Attack = card.Attack;
        target.AttackCost = card.AttackCost;
        target.Thwart = card.Thwart;
        target.ThwartCost = card.ThwartCost;
        target.Health = card.Health;

        target.IsUnique = card.IsUnique;
        target.DeckLimit = card.DeckLimit;
        target.Traits = card.Traits;
        target.Text = card.Text;
        target.Flavor = card.Flavor;
        target.ImagePath = card.ImagePath;
        target.DateUpdate = DateTime.Now;

        _store.Link();
    }

    public void Delete(int id)
    {
        var card = _store.Cards.FirstOrDefault(c => c.Id == id);
        if (card is not { IsUserCreated: true }) return;

        foreach (var deck in _store.Decks)
        {
            foreach (var slot in deck.Slots.Where(s => s.CardId == id).ToList())
                deck.Slots.Remove(slot);
        }

        _store.Cards.Remove(card);
        _store.Link();
    }

    public Card Add(Card card)
    {
        card.Id = _store.NextCardId();
        card.IsUserCreated = true;
        card.DateCreation = card.DateUpdate = DateTime.Now;
        _store.Cards.Add(card);
        _store.Link();
        return card;
    }

    public Card? GetByCode(string code) => _store.Cards.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase));
}