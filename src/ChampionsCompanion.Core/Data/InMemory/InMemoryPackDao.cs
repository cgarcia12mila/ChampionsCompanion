using ChampionsCompanion.Core.Model;

namespace ChampionsCompanion.Core.Data.InMemory;

/// <summary>Phase 1 implementation of <see cref="IHeroDao"/>, over <see cref="InMemoryDataStore"/>.</summary>
public class InMemoryPackDao : IPackDao
{
    private readonly InMemoryDataStore _store;

    public InMemoryPackDao() : this(InMemoryDataStore.Instance) { }

    public InMemoryPackDao(InMemoryDataStore store) => _store = store;

    public IReadOnlyList<Pack> GetAll() => _store.Packs.OrderBy(c => c.Code).ToList();

    // TODO: implement the other methods of ICardDao. After a change that adds or modifies
    // a card, call _store.Link() so its Aspect, Type, Pack and Hero references are set.
}
