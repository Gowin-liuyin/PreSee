using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PreSee.App.Engines;

/// <summary>
/// Image preview with hardware-accelerated rendering and zoom support.
/// </summary>
internal class ImagePreviewEngine : IPreviewEngine
{
    private Image? _image;

    public Control CreatePreviewContent(string filePath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(filePath);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bitmap.EndInit();
        bitmap.Freeze(); // Allow cross-thread access

        _image = new Image
        {
            Source = bitmap,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.Both,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);

        var scrollViewer = new ScrollViewer
        {
            Content = _image,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E))
        };

        return scrollViewer;
    }

    public void Dispose()
    {
        _image = null;
    }
}
