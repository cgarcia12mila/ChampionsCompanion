using System.IO;
using System.Windows.Media.Imaging;

namespace ChampionsCompanion.App.Helpers;

public static class ImageLoader
{
    public static BitmapImage? Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            var uri = Uri.TryCreate(path, UriKind.Absolute, out var absolute) &&
                      (absolute.IsFile || absolute.Scheme is "http" or "https")
                ? absolute
                : new Uri("pack://application:,,,/" + path.TrimStart('/'));

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            if (uri.IsFile)
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.UriSource = uri;
            image.EndInit();
            return image;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Image '{path}' failed: {ex.Message}");
            return null;
        }
    }
}