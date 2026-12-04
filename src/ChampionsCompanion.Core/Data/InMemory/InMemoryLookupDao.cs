using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="ILookupDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryLookupDao : ILookupDao
{
    private readonly InMemoryDataStore _store;

    public InMemoryLookupDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryLookupDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Aspect> GetAspects() =>
        _store.Aspects.Where(a => Aspect.PlayerCodes.Contains(a.Code)).OrderBy(a => a.Id).ToList();

    public IReadOnlyList<CardType> GetCardTypes() =>
        _store.CardTypes.Where(t => CardType.PlayerCodes.Contains(t.Code)).OrderBy(t => t.Id).ToList();
}