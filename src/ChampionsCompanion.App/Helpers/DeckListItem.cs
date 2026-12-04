using ChampionsCompanion.App.Helpers;
using ChampionsCompanion.Core.Model;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App;

public class DeckListItem
{
    public DeckListItem(Deck deck, IReadOnlyList<string> problems, string? imagePath)
    {
        Deck = deck;
        Problems = problems;
        ImagePath = imagePath;
        Thumbnail = ImageLoader.Load(imagePath);
    }

    public Deck Deck { get; }
    public IReadOnlyList<string> Problems { get; }
    public BitmapImage? Thumbnail { get; }
    public string? ImagePath { get; }

    public bool IsComplete => Problems.Count == 0;
    public string Name => Deck.Name;
    public string HeroName => Deck.Hero?.Name ?? "";
    public string AspectName => Deck.Aspect?.Name ?? "No aspect";
    public string? AspectCode => Deck.Aspect?.Code;
    public int CardCount => Deck.CardCount;
    public string DateText => Deck.DateUpdate.ToString("yyyy-MM-dd HH:mm");

    public string StatusText => IsComplete ? "Complete" : "Incomplete";

    public string StatusTooltip => IsComplete
        ? "All rules are met."
        : string.Join(Environment.NewLine, Problems);
}