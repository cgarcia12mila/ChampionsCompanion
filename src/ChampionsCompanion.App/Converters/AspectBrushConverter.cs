using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App.Converters
{
    public class AspectBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var code = value as string;

            // Look up "Aspect.<code>" in the application resources, falling back to Aspect.basic.
            if (!string.IsNullOrEmpty(code) &&
                Application.Current.TryFindResource("Aspect." + code) is Brush brush)
            {
                return brush;
            }

            return Application.Current.FindResource("Aspect.basic");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
