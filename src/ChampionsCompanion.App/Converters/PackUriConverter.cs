using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App.Converters
{
    /// <summary>
    /// Turns Card.ImagePath into an image. Relative paths ("Images/Cards/01058.png") load from the app resources;
    /// absolute file paths and http(s) URLs load directly. Returns null when the image can't load.
    /// </summary>
    public class PackUriConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string path || string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                var uri = Uri.TryCreate(path, UriKind.Absolute, out var absolute) &&
                          (absolute.IsFile || absolute.Scheme is "http" or "https")
                    ? absolute
                    : new Uri("pack://application:,,,/" + path.TrimStart('/'));

                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;   // releases the file right after loading
                if (uri.IsFile)
                    image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.UriSource = uri;
                image.EndInit();
                return image;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}