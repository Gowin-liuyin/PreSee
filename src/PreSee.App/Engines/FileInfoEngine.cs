using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PreSee.App.Engines;

/// <summary>
/// Fallback engine that displays file metadata when preview is not supported.
/// </summary>
internal class FileInfoEngine : IPreviewEngine
{
    public Control CreatePreviewContent(string filePath)
    {
        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        // Large icon placeholder
        var iconText = new TextBlock
        {
            Text = GetFileTypeIcon(Path.GetExtension(filePath)),
            FontSize = 64,
            Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0x60, 0x60)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 24)
        };
        panel.Children.Add(iconText);

        // File name
        var nameText = new TextBlock
        {
            Text = Path.GetFileName(filePath),
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 600,
            Margin = new Thickness(0, 0, 0, 16)
        };
        panel.Children.Add(nameText);

        try
        {
            var fi = new FileInfo(filePath);
            if (fi.Exists)
            {
                AddInfoRow(panel, "Size", FormatFileSize(fi.Length));
                AddInfoRow(panel, "Created", fi.CreationTime.ToString("yyyy-MM-dd HH:mm:ss"));
                AddInfoRow(panel, "Modified", fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
                AddInfoRow(panel, "Type", Path.GetExtension(filePath).ToUpperInvariant() + " File");
            }
            else if (Directory.Exists(filePath))
            {
                var di = new DirectoryInfo(filePath);
                AddInfoRow(panel, "Type", "Folder");
                AddInfoRow(panel, "Created", di.CreationTime.ToString("yyyy-MM-dd HH:mm:ss"));
                AddInfoRow(panel, "Modified", di.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
            }
        }
        catch
        {
            AddInfoRow(panel, "Info", "Unable to read file information");
        }

        return new ScrollViewer
        {
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E))
        };
    }

    private static void AddInfoRow(StackPanel parent, string label, string value)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 3, 0, 3)
        };

        row.Children.Add(new TextBlock
        {
            Text = label + ":  ",
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80)),
            MinWidth = 90
        });

        row.Children.Add(new TextBlock
        {
            Text = value,
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromRgb(0xC0, 0xC0, 0xC0))
        });

        parent.Children.Add(row);
    }

    private static string GetFileTypeIcon(string ext) => ext.ToLowerInvariant() switch
    {
        ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "📦",
        ".pdf" => "📄",
        ".mp3" or ".wav" or ".flac" or ".ogg" or ".m4a" => "🎵",
        ".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => "🎬",
        ".doc" or ".docx" => "📝",
        ".xls" or ".xlsx" => "📊",
        ".ppt" or ".pptx" => "📽",
        ".exe" or ".dll" => "⚙",
        _ => "📄"
    };

    private static string FormatFileSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024.0):F1} MB",
        _ => $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB"
    };

    public void Dispose() { }
}
