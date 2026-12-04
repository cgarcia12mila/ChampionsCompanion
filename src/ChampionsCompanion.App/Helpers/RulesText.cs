using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ChampionsCompanion.App.Helpers;

public static class RulesText
{
    public static readonly DependencyProperty MarkupProperty =
        DependencyProperty.RegisterAttached("Markup", typeof(string), typeof(RulesText),
            new PropertyMetadata(null, OnMarkupChanged));

    public static string? GetMarkup(DependencyObject d) => (string?)d.GetValue(MarkupProperty);
    public static void SetMarkup(DependencyObject d, string? value) => d.SetValue(MarkupProperty, value);

    // Order matters: [[TRAIT]] must match before [icon].
    private static readonly Regex Tokens = new(
        @"<b>|</b>|<i>|</i>|<br\s*/?>|\r?\n|\[\[(.+?)\]\]|\[(\w+)\]",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static void OnMarkupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock tb) return;

        tb.Inlines.Clear();
        if (e.NewValue is not string text || text.Length == 0) return;

        bool bold = false, italic = false;
        int pos = 0;

        foreach (Match m in Tokens.Matches(text))
        {
            if (m.Index > pos)
                tb.Inlines.Add(Styled(text[pos..m.Index], bold, italic));
            pos = m.Index + m.Length;

            if (m.Groups[1].Success)            // [[TRAIT]]
            {
                tb.Inlines.Add(Styled(m.Groups[1].Value, true, true));
                continue;
            }

            if (m.Groups[2].Success)            // [energy]
            {
                var icon = CreateIcon(m.Groups[2].Value);
                tb.Inlines.Add(icon ?? Styled(m.Value, bold, italic));
                continue;
            }

            switch (m.Value.ToLowerInvariant())
            {
                case "<b>": bold = true; break;
                case "</b>": bold = false; break;
                case "<i>": italic = true; break;
                case "</i>": italic = false; break;
                default: tb.Inlines.Add(new LineBreak()); break;   // <br> or newline
            }
        }

        if (pos < text.Length)
            tb.Inlines.Add(Styled(text[pos..], bold, italic));
    }

    private static Run Styled(string text, bool bold, bool italic) => new(text)
    {
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal
    };

    private static Inline? CreateIcon(string name)
    {
        var (geometryKey, brushKey) = name.ToLowerInvariant() switch
        {
            "energy" => ("Icon.Energy", "Resource.Energy"),
            "physical" => ("Icon.Physical", "Resource.Physical"),
            "mental" => ("Icon.Mental", "Resource.Mental"),
            "wild" => ("Icon.Wild", "Resource.Wild"),
            _ => (null, null)
        };

        if (geometryKey is null ||
            Application.Current.TryFindResource(geometryKey) is not Geometry geometry ||
            Application.Current.TryFindResource(brushKey!) is not Brush background)
            return null;

        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(new Path
        {
            Data = geometry,
            Stroke = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent
        });

        var badge = new Border
        {
            Background = background,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(2),
            Margin = new Thickness(1, 0, 1, 0),
            Child = new Viewbox { Width = 14, Height = 14, Child = canvas }
        };

        return new InlineUIContainer(badge) { BaselineAlignment = BaselineAlignment.Center };
    }
}