using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ChampionsCompanion.App.Views;

public enum DialogButtonStyle { Default, Accent, Danger }

public record DialogButton(string Text, DialogButtonStyle Style = DialogButtonStyle.Default);

public partial class ConfirmDialog : Window
{
    private int _result = -1;

    private ConfirmDialog(string title, string message, IReadOnlyList<DialogButton> buttons, IEnumerable<string>? bullets)
    {
        InitializeComponent();

        TextTitle.Text = title;
        TextMessage.Text = message;

        var items = bullets?.ToList();
        if (items is { Count: > 0 })
        {
            ListBullets.ItemsSource = items;
            ListBullets.Visibility = Visibility.Visible;
        }

        for (var i = 0; i < buttons.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Content = buttons[i].Text,
                Height = 32,
                Margin = new Thickness(4, 0, 4, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            switch (buttons[i].Style)
            {
                case DialogButtonStyle.Accent:
                    button.Background = (Brush)FindResource("AccentBrush");
                    button.Foreground = Brushes.Black;
                    button.FontWeight = FontWeights.SemiBold;
                    break;
                case DialogButtonStyle.Danger:
                    button.Background = (Brush)FindResource("ErrorTextBrush");
                    button.Foreground = Brushes.Black;
                    button.FontWeight = FontWeights.SemiBold;
                    break;
            }

            button.Click += (_, _) =>
            {
                _result = index;
                Close();
            };
            PanelButtons.Children.Add(button);
        }
    }

    public static int Show(Window? owner, string title, string message,
        IReadOnlyList<DialogButton> buttons, IEnumerable<string>? bullets = null)
    {
        var dialog = new ConfirmDialog(title, message, buttons, bullets)
        {
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.ShowDialog();
        return dialog._result;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        _result = -1;
        Close();
    }

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is not Button)
            DragMove();
    }
}