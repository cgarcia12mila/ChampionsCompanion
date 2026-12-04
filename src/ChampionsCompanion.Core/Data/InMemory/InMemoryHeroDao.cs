using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="IHeroDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryHeroDao : IHeroDao
{
    private readonly InMemoryDataStore _store;

    public InMemoryHeroDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryHeroDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Hero> GetAll() => _store.Heroes.OrderBy(c => c.Code).ToList();

    // TODO: implement the other methods of ICardDao. After a change that adds or modifies
    // a card, call _store.Link() so its Aspect, Type, Pack and Hero references are set.
}
