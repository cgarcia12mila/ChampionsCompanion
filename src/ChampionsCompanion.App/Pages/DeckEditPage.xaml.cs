using ChampionsCompanion.App.Helpers;
using ChampionsCompanion.App.Views;
using ChampionsCompanion.Core.Model;
using Microsoft.Win32;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App.Pages;

/// <summary>A card in the "Add cards" list. Copies change in place, so the row updates itself.</summary>
public class BrowserRow : INotifyPropertyChanged
{
    private int _copies;

    public BrowserRow(Card card, int copies)
    {
        Card = card;
        _copies = copies;
    }

    public Card Card { get; }
    public int Limit => Card.EffectiveDeckLimit;

    public int Copies
    {
        get => _copies;
        set
        {
            if (_copies == value) return;
            _copies = value;
            Notify();
            Notify(nameof(CopiesText));
            Notify(nameof(CanAdd));
            Notify(nameof(InDeck));
        }
    }

    public string CopiesText => $"{Copies} / {Limit}";
    public bool CanAdd => Copies < Limit;
    public bool InDeck => Copies > 0;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>A card in the deck list. Rebuilt whenever the deck changes.</summary>
public class DeckRow
{
    public DeckRow(Card card, int copies)
    {
        Card = card;
        Copies = copies;
    }

    public Card Card { get; }
    public int Copies { get; }

    public string Group => Card.Type?.Name ?? "Other";
    public bool IsLocked => Card.IsHeroDeckCard;
    public string CopiesLabel => $"×{Copies}";
    public bool CanAddMore => Copies < Card.EffectiveDeckLimit;

    public Visibility EditVisibility => IsLocked ? Visibility.Collapsed : Visibility.Visible;
    public Visibility LockedVisibility => IsLocked ? Visibility.Visible : Visibility.Collapsed;
}

public partial class DeckEditPage : Page
{
    private const string AllTag = "all";

    /// <summary>Group order in "In this deck". Names are the card type names; adjust if yours differ.</summary>
    private static readonly string[] GroupOrder = { "Hero", "Ally", "Event", "Resource", "Support", "Upgrade" };

    private readonly Deck? _original;
    private readonly Deck _deck;
    private readonly Dictionary<int, Card> _cards;
    private readonly List<Hero> _heroes;
    private readonly List<Aspect> _aspects;
    private readonly Dictionary<int, BrowserRow> _browserById = new();
    private ICollectionView? _browserView;
    private bool _loading = true;

    public DeckEditPage()
    {
        InitializeComponent();

        _original = MainWindow.EditingDeck;
        MainWindow.EditingDeck = null;
        _deck = CopyForEdit(_original);
        _cards = AppServices.Cards.GetAll().ToDictionary(c => c.Id);
        _heroes = AppServices.Heroes.GetAll().OrderBy(h => h.Name).ToList();
        _aspects = AppServices.Lookups.GetAspects()
            .Where(a => a.Code is not (Aspect.Hero or Aspect.Basic))
            .ToList();

        TitleText.Text = _original == null ? "New deck" : "Edit deck";

        FillHeroes();
        FillAspects();
        FillFilters();
        NameBox.Text = _deck.Name;
        SetImagePreview();
        RebuildBrowser();
        RebuildDeckList();
        RefreshStatus();

        _loading = false;
    }

    private static Deck CopyForEdit(Deck? source)
    {
        if (source == null)
            return new Deck { DateCreation = DateTime.Now, DateUpdate = DateTime.Now };

        var copy = new Deck
        {
            Id = source.Id,
            Name = source.Name,
            HeroId = source.HeroId,
            Hero = source.Hero,
            AspectId = source.AspectId,
            Aspect = source.Aspect,
            ImagePath = source.ImagePath,
            DateCreation = source.DateCreation,
            DateUpdate = source.DateUpdate
        };

        foreach (var slot in source.Slots)
        {
            copy.Slots.Add(new DeckSlot
            {
                Id = slot.Id,
                DeckId = slot.DeckId,
                CardId = slot.CardId,
                Card = slot.Card,
                Quantity = slot.Quantity
            });
        }

        return copy;
    }

    private void FillHeroes()
    {
        HeroBox.ItemsSource = _heroes;
        HeroBox.SelectedItem = _heroes.FirstOrDefault(h => h.Id == _deck.HeroId);
    }

    private void FillAspects()
    {
        foreach (var aspect in _aspects)
        {
            var radio = new RadioButton
            {
                Content = aspect.Name,
                Tag = aspect.Id,
                GroupName = "Aspect",
                IsChecked = aspect.Id == _deck.AspectId,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            radio.Checked += AspectRadio_Checked;
            AspectPanel.Children.Add(radio);
        }
    }

    private void FillFilters()
    {
        TypeBox.Items.Add(new ComboBoxItem { Content = "All types", Tag = AllTag });
        foreach (var type in AppServices.Lookups.GetCardTypes()
                     .Where(t => t.Code is not (CardType.Hero or CardType.AlterEgo)))
        {
            TypeBox.Items.Add(new ComboBoxItem { Content = type.Name, Tag = type.Id });
        }
        TypeBox.SelectedIndex = 0;

        CostBox.Items.Add(new ComboBoxItem { Content = "Any cost", Tag = AllTag });
        CostBox.Items.Add(new ComboBoxItem { Content = "0–2", Tag = "0-2" });
        CostBox.Items.Add(new ComboBoxItem { Content = "3–4", Tag = "3-4" });
        CostBox.Items.Add(new ComboBoxItem { Content = "5+", Tag = "5+" });
        CostBox.Items.Add(new ComboBoxItem { Content = "X", Tag = "x" });
        CostBox.SelectedIndex = 0;
    }

    private bool HasHero => _heroes.Any(h => h.Id == _deck.HeroId);

    private int CopiesOf(int cardId) =>
        _deck.Slots.FirstOrDefault(s => s.CardId == cardId)?.Quantity ?? 0;

    private void RebuildBrowser()
    {
        var copies = _deck.Slots.ToDictionary(s => s.CardId, s => s.Quantity);
        int? aspectId = _deck.AspectId;

        var rows = _cards.Values
            .Where(c => !c.IsHidden && !c.IsHeroCard
                        && c.Type?.Code is not (CardType.Hero or CardType.AlterEgo))
            .Where(c => c.Aspect?.Code == Aspect.Basic || (aspectId != null && c.AspectId == aspectId))
            .OrderBy(c => c.Title).ThenBy(c => c.Subtitle)
            .Select(c => new BrowserRow(c, copies.GetValueOrDefault(c.Id)))
            .ToList();

        _browserById.Clear();
        foreach (var row in rows)
            _browserById[row.Card.Id] = row;

        ListBrowser.ItemsSource = rows;
        _browserView = CollectionViewSource.GetDefaultView(rows);
        _browserView.Filter = FilterBrowser;
    }

    private void RebuildDeckList()
    {
        var rows = _deck.Slots
            .Where(s => _cards.ContainsKey(s.CardId))
            .Select(s => new DeckRow(_cards[s.CardId], s.Quantity))
            .OrderBy(r => GroupRank(r.Group))
            .ThenBy(r => r.Card.Title)
            .ToList();

        ListDeck.ItemsSource = rows;
        ListDeck.Items.GroupDescriptions.Clear();
        ListDeck.Items.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DeckRow.Group)));
    }

    private static int GroupRank(string group)
    {
        int index = Array.IndexOf(GroupOrder, group);
        return index < 0 ? GroupOrder.Length : index;
    }

    private bool FilterBrowser(object obj)
    {
        var row = (BrowserRow)obj;
        var card = row.Card;

        string search = SearchBox.Text.Trim();
        if (search.Length > 0 && !card.ToString().Contains(search, StringComparison.OrdinalIgnoreCase))
            return false;

        if (SelectedTag(TypeBox) is int typeId && card.TypeId != typeId)
            return false;

        if (SelectedTag(CostBox) is string cost && !MatchesCost(card, cost))
            return false;

        return true;
    }

    private static bool MatchesCost(Card card, string tag) => tag switch
    {
        "x" => card.Cost == Card.CostX,
        "0-2" => card.Cost is >= 0 and <= 2,
        "3-4" => card.Cost is >= 3 and <= 4,
        "5+" => card.Cost >= 5,
        _ => true
    };

    private static object? SelectedTag(ComboBox combo)
    {
        var tag = (combo.SelectedItem as ComboBoxItem)?.Tag;
        return tag is string s && s == AllTag ? null : tag;
    }

    private void RefreshStatus()
    {
        var problems = DeckRules.Problems(_deck, _cards).ToList();
        if (!HasHero)
            problems.Insert(0, "Choose a hero.");

        bool complete = problems.Count == 0;
        int count = _deck.CardCount;

        SizeBar.Value = Math.Min(count, Deck.MaxCards);
        CountText.Text = $"{count} / {Deck.MinCards}–{Deck.MaxCards} cards";

        StatusChipText.Text = complete ? "Complete" : "Incomplete";
        StatusChip.Background = (Brush)FindResource(complete ? "StatusOkBackground" : "StatusBadBackground");

        StatusMessage.Text = complete ? "All rules are met." : problems[0];
        StatusMessage.ToolTip = complete ? null : string.Join(Environment.NewLine, problems);
    }

    private void AfterDeckChanged()
    {
        RebuildDeckList();
        RefreshStatus();
    }

    private void AddCopy(Card card)
    {
        if (CopiesOf(card.Id) >= card.EffectiveDeckLimit)
            return;

        var slot = _deck.Slots.FirstOrDefault(s => s.CardId == card.Id);
        if (slot == null)
            _deck.Slots.Add(new DeckSlot { CardId = card.Id, Card = card, Quantity = 1 });
        else
            slot.Quantity++;

        if (_browserById.TryGetValue(card.Id, out var row))
            row.Copies = CopiesOf(card.Id);

        AfterDeckChanged();
    }

    private void RemoveCopy(Card card)
    {
        var slot = _deck.Slots.FirstOrDefault(s => s.CardId == card.Id);
        if (slot == null)
            return;

        if (slot.Quantity > 1)
            slot.Quantity--;
        else
            _deck.Slots.Remove(slot);

        if (_browserById.TryGetValue(card.Id, out var row))
            row.Copies = CopiesOf(card.Id);

        AfterDeckChanged();
    }

    private void AspectRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not RadioButton { Tag: int aspectId })
            return;

        var newAspect = _aspects.First(a => a.Id == aspectId);

        var clashing = _deck.Slots
            .Where(s => _cards.TryGetValue(s.CardId, out var c) &&
                        !c.IsHeroCard && c.Aspect?.Code != Aspect.Basic && c.AspectId != aspectId)
            .ToList();

        if (clashing.Count > 0)
        {
            var choice = ConfirmDialog.Show(Window.GetWindow(this),
                $"Switch to {newAspect.Name}?",
                $"{clashing.Sum(s => s.Quantity)} cards in this deck are from another aspect. A {newAspect.Name} deck can't use them.",
                [new($"Remove {clashing.Sum(s => s.Quantity)} cards", DialogButtonStyle.Accent),
             new("Keep them (incomplete)"),
             new("Cancel")]);

            if (choice == 2 || choice == -1)
            {
                RevertAspect();
                return;
            }

            if (choice == 0)
                foreach (var slot in clashing)
                    _deck.Slots.Remove(slot);
        }

        _deck.AspectId = aspectId;
        _deck.Aspect = newAspect;
        RebuildBrowser();
        RefreshStatus();
    }

    private void RevertAspect()
    {
        _loading = true;
        foreach (RadioButton radio in AspectPanel.Children)
            radio.IsChecked = (int)radio.Tag == _deck.AspectId;
        _loading = false;
    }

    private Hero? _lastHero;

    private void HeroBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || HeroBox.SelectedItem is not Hero hero || hero.Id == _deck.HeroId)
            return;

        // Only ask when there are hero cards to replace.
        bool hasHeroCards = _deck.Slots.Any(s => _cards.TryGetValue(s.CardId, out var c) && c.IsHeroDeckCard);
        if (hasHeroCards)
        {
            var old = _deck.Hero?.Name ?? "the current hero";
            var choice = ConfirmDialog.Show(Window.GetWindow(this),
                $"Change hero to {hero.Name}?",
                $"{old}'s hero cards will be replaced by {hero.Name}'s. Your other cards stay in the deck.",
                [new("Change hero", DialogButtonStyle.Accent), new("Cancel")]);

            if (choice != 0)
            {
                _loading = true;
                HeroBox.SelectedItem = _deck.Hero;   // put back the old hero
                _loading = false;
                return;
            }
        }

        ApplyHero(hero);
    }

    private void ApplyHero(Hero hero)
    {
        foreach (var slot in _deck.Slots
                     .Where(s => _cards.TryGetValue(s.CardId, out var c) && c.IsHeroDeckCard)
                     .ToList())
            _deck.Slots.Remove(slot);

        _deck.HeroId = hero.Id;
        _deck.Hero = hero;

        foreach (var card in _cards.Values.Where(c => c.IsHeroDeckCard && c.HeroId == hero.Id))
            _deck.Slots.Add(new DeckSlot { CardId = card.Id, Card = card, Quantity = card.Quantity });

        SetImagePreview();
        AfterDeckChanged();
    }

    private bool _dirty;

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_loading) _dirty = true;
    }

    private void ButtonCancel_Click(object sender, RoutedEventArgs e)
    {
        if (!_dirty)
        {
            GoBack();
            return;
        }

        var choice = ConfirmDialog.Show(Window.GetWindow(this),
            "Save your changes?",
            $"You changed \"{(_deck.Name == "" ? "this deck" : _deck.Name)}\". If you leave now, those changes are lost.",
            [new("Save", DialogButtonStyle.Accent), new("Don't save"), new("Cancel")]);

        switch (choice)
        {
            case 0 when TrySave():
                GoBack();
                break;
            case 1:
                GoBack();
                break;
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => _browserView?.Refresh();

    private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e) => _browserView?.Refresh();

    private void AddCard_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is BrowserRow row)
            AddCopy(row.Card);
    }

    private void DeckAdd_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is DeckRow { IsLocked: false } row)
            AddCopy(row.Card);
    }

    private void DeckRemove_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is DeckRow { IsLocked: false } row)
            RemoveCopy(row.Card);
    }

    private void ButtonChangeImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a deck image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.webp"
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        _deck.ImagePath = dialog.FileName;
        SetImagePreview();
    }

    private void ButtonResetImage_Click(object sender, RoutedEventArgs e)
    {
        _deck.ImagePath = null;
        SetImagePreview();
    }

    private void ButtonSave_Click(object sender, RoutedEventArgs e)
    {
        if (TrySave())
            GoBack();
    }

    private bool TrySave()
    {
        string name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ErrorText.Text = "Give the deck a name.";
            return false;
        }

        if (!HasHero)
        {
            ErrorText.Text = "Choose a hero.";
            return false;
        }

        ErrorText.Text = "";
        _deck.Name = name;

        if (_original == null)
            AppServices.Decks.Add(_deck);
        else
            AppServices.Decks.Update(_deck);

        _dirty = false;
        return true;
    }

    private void GoBack()
    {
        var main = (MainWindow)Window.GetWindow(this);
        main.Navigate(typeof(DecksPage));
    }


    private void SetImagePreview() =>
    ImagePreview.Source = ImageLoader.Load(_deck.ImagePath ?? DefaultHeroImage());

    private string? DefaultHeroImage() => _heroes.FirstOrDefault(h => h.Id == _deck.HeroId)?.ImagePath;

    private void List_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;

        var forwarded = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = sender
        };

        if (((FrameworkElement)sender).Parent is UIElement parent)
            parent.RaiseEvent(forwarded);
    }
}