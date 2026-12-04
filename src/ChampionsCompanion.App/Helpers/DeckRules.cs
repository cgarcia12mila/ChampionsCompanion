namespace ChampionsCompanion.Core.Model;

/// <summary>Deck validation shared by the deck list and the deck editor.</summary>
public static class DeckRules
{
    /// <summary>
    /// Every rule problem in the deck, in display order. An empty list means the deck is complete.
    /// </summary>
    /// <param name="deck">The deck to check.</param>
    /// <param name="cards">Every card, keyed by Id, so slots can be checked against their card.</param>
    public static IReadOnlyList<string> Problems(Deck deck, IReadOnlyDictionary<int, Card> cards)
    {
        var problems = new List<string>();

        // S1: an aspect is required.
        if (deck.AspectId == null)
            problems.Add("S1: choose an aspect.");

        // S2: 40 to 50 cards, hero cards included.
        int count = deck.CardCount;
        if (count < Deck.MinCards)
            problems.Add($"S2: {count} cards. Add at least {Deck.MinCards - count} more.");
        else if (count > Deck.MaxCards)
            problems.Add($"S2: {count} cards. Remove at least {count - Deck.MaxCards}.");

        foreach (var slot in deck.Slots)
        {
            if (!cards.TryGetValue(slot.CardId, out var card))
            {
                problems.Add($"Card {slot.CardId} is missing from the card list.");
                continue;
            }

            // S5: no more copies than the card's deck limit.
            if (slot.Quantity > card.EffectiveDeckLimit)
                problems.Add($"S5: {card.Title} has {slot.Quantity} copies; the limit is {card.EffectiveDeckLimit}.");

            if (!AllowedInDeck(card, deck))
                problems.Add($"{card.Title} is not allowed with this deck's hero or aspect.");
        }

        return problems;
    }

    /// <summary>
    /// True when the card may be in the deck. Basic cards are always allowed. Hero cards are allowed
    /// only for the deck's own hero. Other cards must match the deck's aspect. While the deck has no
    /// aspect, aspect cards are allowed, and S1 reports the missing aspect instead.
    /// </summary>
    public static bool AllowedInDeck(Card card, Deck deck)
    {
        var code = card.Aspect?.Code;

        if (code == Aspect.Basic)
            return true;

        if (card.IsHeroCard)
            return card.HeroId == deck.HeroId;

        if (deck.AspectId == null)
            return true;

        return card.AspectId == deck.AspectId;
    }
}