using System.Threading.Tasks;
using System.Windows;
using ChampionsCompanion.App.Views;

namespace ChampionsCompanion.App;

public partial class App : Application
{
    private static readonly TimeSpan MinimumSplashTime = TimeSpan.FromSeconds(5);

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        var splash = new SplashWindow();
        splash.Show();
        splash.AnimateProgress(MinimumSplashTime);

        var loading = LoadDataAsync();
        await Task.WhenAll(loading, Task.Delay(MinimumSplashTime));

        if (!await loading)
        {
            Shutdown();
            return;
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        splash.Close();
    }

    private static async Task<bool> LoadDataAsync()
    {
        while (true)
        {
            try
            {
                await Task.Run(AppServices.UseInMemoryData);
                return true;
            }
            catch (Exception ex)
            {
                var choice = ConfirmDialog.Show(
                    null,
                    "Can't connect to the card database",
                    ex.Message,
                    [new("Retry", DialogButtonStyle.Accent), new("Exit")]);

                if (choice != 0)
                    return false;
            }
        }
    }
}