using ChampionsCompanion.Core.Model;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace ChampionsCompanion.App.Pages;

/// <summary>C.1 Card list. TODO: everything; this only shows how to read from a DAO.</summary>
public partial class CardsPage : Page
{
    private ICollectionView? _view;

    private IReadOnlyList<Card> cards = [];
    private readonly IReadOnlyList<Hero> heroes = AppServices.Heroes.GetAll();
    private readonly IReadOnlyList<Pack> packs = AppServices.Packs.GetAll();

    private bool globalUpdate = false;

    public CardsPage()
    {
        InitializeComponent();

        ComboBoxAspect.Items.Add("All");
        foreach (var code in Aspect.PlayerCodes)
            ComboBoxAspect.Items.Add(CultureInfo.CurrentCulture.TextInfo.ToTitleCase(code));
        ComboBoxAspect.SelectedIndex = 0;

        ComboBoxType.Items.Add("All");
        foreach (var code in CardType.PlayerCodes)
            ComboBoxType.Items.Add(CultureInfo.CurrentCulture.TextInfo.ToTitleCase(code).Replace("_", " "));
        ComboBoxType.SelectedIndex = 0;

        ComboBoxCost.Items.Add("Any");
        for (int i = 0; i <= 9; i++)
            ComboBoxCost.Items.Add(i);
        ComboBoxCost.SelectedIndex = 0;

        ComboBoxPack.Items.Add("All");
        foreach (var pack in packs)
            ComboBoxPack.Items.Add(CultureInfo.CurrentCulture.TextInfo.ToTitleCase(pack.Name));
        ComboBoxPack.SelectedIndex = 0;

        ComboBoxHero.Items.Add("Only for Hero aspect");
        ComboBoxHero.SelectedIndex = 0;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        cards = AppServices.Cards.GetAll();
        _view = CollectionViewSource.GetDefaultView(cards);
        _view.Filter = FilterCard;

        CardsGrid.ItemsSource = _view;
        CardsList.ItemsSource = _view;

        UpdateCount();

        // Keep the current view mode when returning from the editor.
        if (ButtonGridView.IsChecked != true && ButtonCardsView.IsChecked != true)
            ButtonGridView.IsChecked = true;
    }

    private bool FilterCard(object item)
    {
        if (item is not Card card) return false;

        var text = SearchBox.Text.Trim();
        if (text.Length > 0 && !Contains(card.Title, text) && !Contains(card.Subtitle, text))
            return false;

        if (ComboBoxAspect.SelectedIndex > 0 &&
            ComboBoxAspect.SelectedItem is string aspect &&
            !string.Equals(card.Aspect.Code, aspect, StringComparison.OrdinalIgnoreCase))
            return false;

        if (ComboBoxType.SelectedIndex > 0 &&
            ComboBoxType.SelectedItem is string type &&
            !string.Equals(card.Type.Code, type, StringComparison.OrdinalIgnoreCase))
            return false;

        if (ComboBoxCost.SelectedIndex > 0 &&
            ComboBoxCost.SelectedItem is int cost &&
            card.Cost != cost)
            return false;

        if (ComboBoxPack.SelectedIndex > 0 &&
            ComboBoxPack.SelectedItem is string pack &&
            !string.Equals(card.Pack.Name, pack, StringComparison.OrdinalIgnoreCase))
            return false;

        if (ComboBoxHero.SelectedIndex > 0 &&
            ComboBoxHero.SelectedItem is string hero &&
            !string.Equals(card.Hero?.Name, hero, StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    private static bool Contains(string? source, string value) =>
    source != null &&
    CultureInfo.CurrentCulture.CompareInfo.IndexOf(
        source, value, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private void UpdateCount() => LabelNumCards.Content = _view?.Cast<object>().Count() ?? 0;

    private void ButtonGridView_Checked(object sender, RoutedEventArgs e)
    {
        CardsGrid.Visibility = Visibility.Visible;
        CardsList.Visibility = Visibility.Collapsed;
        LabelFilter.Content = "Sorted by # (pack position). Double-click a row to edit.";
    }

    private void ButtonCardsView_Checked(object sender, RoutedEventArgs e)
    {
        CardsGrid.Visibility = Visibility.Collapsed;
        CardsList.Visibility = Visibility.Visible;
        LabelFilter.Content = "Filters kept when switching modes.";
    }

    // Prevent CardsList to pick the scroll event and forwards to parent
    private void CardsList_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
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

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Update();
    private void ComboBoxAspect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ComboBoxAspect.SelectedItem is string aspect &&
            string.Equals("Hero", aspect, StringComparison.OrdinalIgnoreCase))
        {
            ComboBoxHero.IsEnabled = true;
            ComboBoxHero.Items.Clear();
            ComboBoxHero.Items.Add("All");
            foreach (var hero in heroes)
                ComboBoxHero.Items.Add(hero.Name);
            ComboBoxHero.SelectedIndex = 0;
        }
        else
        {
            ComboBoxHero.IsEnabled = false;
            ComboBoxHero.Items.Clear();
            ComboBoxHero.Items.Add("Only for Hero aspect");
            ComboBoxHero.SelectedIndex = 0;
        }

        Update();
    }

    private void ComboBoxType_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();
    private void ComboBoxCost_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();
    private void ComboBoxPack_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();
    private void ComboBoxHero_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();

    private void HyperlinkButton_Click(object sender, RoutedEventArgs e)
    {
        if (SearchBox.Text.Length == 0 && ComboBoxAspect.SelectedIndex == 0 && ComboBoxType.SelectedIndex == 0 &&
            ComboBoxCost.SelectedIndex == 0 && ComboBoxPack.SelectedIndex == 0) return;

        globalUpdate = true;

        SearchBox.Clear();
        ComboBoxAspect.SelectedIndex = 0;
        ComboBoxType.SelectedIndex = 0;
        ComboBoxCost.SelectedIndex = 0;
        ComboBoxPack.SelectedIndex = 0;

        globalUpdate = false;

        Update();
    }

    private void Update()
    {
        if (globalUpdate) return;

        if (_view == null) return;
        _view.Refresh();
        UpdateCount();
    }

    private void Row_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGridRow row && row.Item is Card card)
        {
            CardEdit(card);
            e.Handled = true;
        }
    }

    private void CardItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListViewItem container && container.DataContext is Card card)
        {
            CardEdit(card);
            e.Handled = true;
        }
    }

    private void CardEdit(Card card)
    {
        if (Window.GetWindow(this) is MainWindow main)
        {
            main.Navigate(typeof(CardEditPage), card);
        }
    }

    private void ButtonAddCard_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main)
            main.Navigate(typeof(CardEditPage), null);
    }
}
