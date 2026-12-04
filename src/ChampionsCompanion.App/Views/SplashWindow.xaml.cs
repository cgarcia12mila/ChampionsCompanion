using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace ChampionsCompanion.App.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    /// <summary>Fills the progress bar over <paramref name="duration"/>.</summary>
    public void AnimateProgress(TimeSpan duration)
    {
        var animation = new DoubleAnimation(0, 100, duration)
        {
            FillBehavior = FillBehavior.HoldEnd
        };
        LoadingBar.BeginAnimation(RangeBase.ValueProperty, animation);
    }

    public void SetStatus(string text) => StatusText.Text = text;
}