using ChampionsCompanion.App.Pages;
using ChampionsCompanion.Core.Model;
using Wpf.Ui.Controls;

namespace ChampionsCompanion.App;

public partial class MainWindow : FluentWindow
{
    public static Core.Model.Card? EditingCard { get; set; }
    public static Deck? EditingDeck { get; set; }

    public MainWindow()
    {
        InitializeComponent();

    }

    private void FluentWindow_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        // The card list is the default page (requirements B).
        RootNavigation.Navigate(typeof(CardsPage));
    }

    public bool Navigate(Type pageType, Core.Model.Card? card = null)
    {
        EditingCard = card;
        RootNavigation.GoBack();
        return RootNavigation.Navigate(pageType);
    }
}
