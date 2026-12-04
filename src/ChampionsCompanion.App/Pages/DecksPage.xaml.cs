using ChampionsCompanion.App.Views;
using ChampionsCompanion.Core.Model;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App.Pages;

public partial class DecksPage : Page
{
    private const string AllTag = "all";

    private List<DeckListItem> _items = new();
    private ICollectionView? _view;

    public DecksPage()
    {
        InitializeComponent();
        FillFilters();
    }



    private void FillFilters()
    {
        ComboBoxHero.Items.Clear();
        ComboBoxHero.Items.Add(new ComboBoxItem { Content = "All heroes", Tag = AllTag });
        foreach (var hero in AppServices.Heroes.GetAll())
            ComboBoxHero.Items.Add(new ComboBoxItem { Content = hero.Name, Tag = hero.Id });
        ComboBoxHero.SelectedIndex = 0;

        ComboBoxAspect.Items.Clear();
        ComboBoxAspect.Items.Add(new ComboBoxItem { Content = "All aspects", Tag = AllTag });
        foreach (var aspect in AppServices.Lookups.GetAspects()
                     .Where(a => a.Code is not (Aspect.Hero or Aspect.Basic)))
            ComboBoxAspect.Items.Add(new ComboBoxItem { Content = aspect.Name, Tag = aspect.Code });
        ComboBoxAspect.SelectedIndex = 0;

        ComboBoxStatus.Items.Clear();
        ComboBoxStatus.Items.Add(new ComboBoxItem { Content = "All statuses", Tag = AllTag });
        ComboBoxStatus.Items.Add(new ComboBoxItem { Content = "Complete", Tag = "complete" });
        ComboBoxStatus.Items.Add(new ComboBoxItem { Content = "Incomplete", Tag = "incomplete" });
        ComboBoxStatus.SelectedIndex = 0;
    }

    private void Reload()
    {
        var cards = AppServices.Cards.GetAll().ToDictionary(c => c.Id);
        var heroes = AppServices.Heroes.GetAll().ToDictionary(h => h.Id);

        _items = AppServices.Decks.GetAll()
            .Select(d =>
            {
                string? image = d.ImagePath
                    ?? (heroes.TryGetValue(d.HeroId, out var hero) ? hero.ImagePath : null);

                return new DeckListItem(d, DeckRules.Problems(d, cards), image);
            })
            .ToList();

        ListDecks.ItemsSource = _items;
        _view = CollectionViewSource.GetDefaultView(_items);
        _view.Filter = FilterDeck;
        _view.Refresh();

        UpdateCount();
    }

    private void UpdateCount()
    {
        int total = _items.Count;
        int incomplete = _items.Count(i => !i.IsComplete);

        TextCount.Inlines.Clear();
        TextCount.Inlines.Add(new Run(total.ToString())
        {
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White
        });
        TextCount.Inlines.Add(new Run($" decks · {incomplete} incomplete · sorted by last modified"));
    }

    private bool FilterDeck(object obj)
    {
        var item = (DeckListItem)obj;

        string search = SearchBox.Text.Trim();
        if (search.Length > 0 && !item.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            return false;

        if (SelectedTag(ComboBoxHero) is int heroId && item.Deck.HeroId != heroId)
            return false;

        if (SelectedTag(ComboBoxAspect) is string aspectCode && item.AspectCode != aspectCode)
            return false;

        if (SelectedTag(ComboBoxStatus) is string status)
        {
            if (status == "complete" && !item.IsComplete) return false;
            if (status == "incomplete" && item.IsComplete) return false;
        }

        return true;
    }

    /// <summary>Tag of the selected item, or null for "All".</summary>
    private static object? SelectedTag(ComboBox combo)
    {
        var tag = (combo.SelectedItem as ComboBoxItem)?.Tag;
        return tag is string s && s == AllTag ? null : tag;
    }

    private void Filter_Changed()
    {
        // Ignore events raised while the page is still building.
        if (_view == null) return;
        _view.Refresh();
        UpdateCount();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Filter_Changed();
    private void ComboBoxHero_SelectionChanged(object sender, SelectionChangedEventArgs e) => Filter_Changed();
    private void ComboBoxAspect_SelectionChanged(object sender, SelectionChangedEventArgs e) => Filter_Changed();
    private void ComboBoxStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => Filter_Changed();

    // ---- Actions ----

    private void ButtonNew_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

    private void ButtonEdit_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is DeckListItem item)
            OpenEditor(item.Deck);
    }

    private void Row_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is ListViewItem { DataContext: DeckListItem item })
            OpenEditor(item.Deck);
    }

    /// <summary>Opens the deck editor. A null deck means a new deck.</summary>
    private void OpenEditor(Deck? deck)
    {
        MainWindow.EditingDeck = deck;
        var main = (MainWindow)Window.GetWindow(this);
        main.Navigate(typeof(DeckEditPage));
    }

    private void ButtonDelete_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is not DeckListItem item)
            return;

        var choice = ConfirmDialog.Show(
            Window.GetWindow(this),
            $"Delete \"{item.Name}\"?",
            "This deck will be removed. This can't be undone.",
            [new("Delete", DialogButtonStyle.Danger), new("Cancel")]);

        if (choice != 0)
            return;

        AppServices.Decks.Delete(item.Deck.Id);
        Reload();
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        Reload();
    }
}