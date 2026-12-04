using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data;

/// <summary>
/// Data access object (DAO) for the read-only lists that filters and combo boxes need:
/// aspects, card types, packs and heroes.
/// </summary>
public interface ILookupDao
{
    /// <summary>The player aspects (Aspect.PlayerCodes), ordered by id.</summary>
    IReadOnlyList<Aspect> GetAspects();

    /// <summary>The card types a player deck can contain (CardType.PlayerCodes), ordered by id.</summary>
    IReadOnlyList<CardType> GetCardTypes();
}