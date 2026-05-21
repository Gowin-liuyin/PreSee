using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PreSee.App.Engines;

/// <summary>
/// Plain-text preview with a read-only scrollable text box.
/// </summary>
internal class TextPreviewEngine : IPreviewEngine
{
    private TextBox? _textBox;

    public Control CreatePreviewContent(string filePath)
    {
        var text = File.ReadAllText(filePath);

        // Truncate very large files for performance
        if (text.Length > 5_000_000)
        {
            text = text[..5_000_000] + "\n\n... [File truncated at 5 MB for preview]";
        }

        _textBox = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
            FontSize = 14,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(8),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        return _textBox;
    }

    public void Dispose()
    {
        _textBox = null;
    }
}
