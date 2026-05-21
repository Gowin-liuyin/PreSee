using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MdXaml;

namespace PreSee.App.Engines;

/// <summary>
/// Renders Markdown files to styled WPF FlowDocument using Markdig + MdXaml.
/// </summary>
internal class MarkdownPreviewEngine : IPreviewEngine
{
    private MarkdownScrollViewer? _viewer;

    public Control CreatePreviewContent(string filePath)
    {
        string markdown;
        try
        {
            markdown = File.ReadAllText(filePath);
        }
        catch (Exception ex)
        {
            return new ScrollViewer
            {
                Content = new TextBlock
                {
                    Text = $"Error reading file: {ex.Message}",
                    Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
                    FontSize = 14,
                    Margin = new Thickness(16)
                },
                Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E))
            };
        }

        _viewer = new MarkdownScrollViewer
        {
            Markdown = markdown,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
            FontFamily = new FontFamily("Segoe UI, Cascadia Code, Consolas, monospace"),
            FontSize = 15,
            Padding = new Thickness(8),
            BorderThickness = new Thickness(0)
        };

        return _viewer;
    }

    public void Dispose()
    {
        _viewer = null;
    }
}
