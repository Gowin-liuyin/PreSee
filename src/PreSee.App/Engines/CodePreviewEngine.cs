using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;

namespace PreSee.App.Engines;

/// <summary>
/// Syntax-highlighted code preview using AvalonEdit.
/// </summary>
internal class CodePreviewEngine : IPreviewEngine
{
    private TextEditor? _editor;

    public Control CreatePreviewContent(string filePath)
    {
        _editor = new TextEditor
        {
            IsReadOnly = true,
            FontFamily = new FontFamily("Cascadia Code, Consolas, JetBrains Mono, Fira Code, monospace"),
            FontSize = 14,
            WordWrap = false,
            ShowLineNumbers = true,
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4)),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Options =
            {
                EnableHyperlinks = false,
                EnableEmailHyperlinks = false,
                HighlightCurrentLine = false
            }
        };

        // Apply syntax highlighting based on file extension
        var highlighting = GuessHighlighting(filePath);
        if (highlighting != null)
        {
            _editor.SyntaxHighlighting = highlighting;
        }

        try
        {
            _editor.Load(filePath);
        }
        catch (Exception ex)
        {
            _editor.Text = $"Error loading file: {ex.Message}";
        }

        return _editor;
    }

    private static IHighlightingDefinition? GuessHighlighting(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var name = Path.GetFileName(filePath).ToLowerInvariant();

        // Map file extensions to AvalonEdit's built-in highlighting definitions
        // AvalonEdit 6.3 includes: C#, C++, Java, JavaScript, Python, PHP, PowerShell,
        //   VB, XML, HTML, CSS, JSON, TSQL, Boo, Coco, MarkDown, Patch, TeX, ASP/XHTML, XmlDoc
        var definitionName = ext switch
        {
            // C family
            ".cs" => "C#",
            ".cpp" or ".cc" or ".cxx" or ".c" or ".h" or ".hpp" => "C++",

            // Java & JVM
            ".java" or ".kt" or ".kts" or ".scala" or ".groovy" => "Java",

            // Web
            ".js" or ".jsx" => "JavaScript",
            ".ts" or ".tsx" => "JavaScript",       // JS highlighting is close enough for TS
            ".html" or ".htm" => "HTML",
            ".css" => "CSS",
            ".xml" or ".xaml" or ".axml" or ".csproj" or ".fsproj" or ".props" or ".targets" => "XML",
            ".json" => "JavaScript",                // JS highlighter works well for JSON

            // Scripting
            ".py" => "Python",
            ".php" => "PHP",
            ".ps1" => "PowerShell",
            ".sh" or ".bash" or ".zsh" => null,     // No shell highlighting

            // SQL
            ".sql" => "TSQL",

            // Documents
            ".md" or ".markdown" => "MarkDown",

            // Diffs
            ".patch" or ".diff" => "Patch",

            // Other (no built-in highlighting, but recognizable)
            _ => null
        };

        // Handle special filenames
        if (definitionName == null)
        {
            definitionName = name switch
            {
                "makefile" => null,
                "dockerfile" => null,
                ".gitignore" => null,
                _ => null
            };
        }

        if (definitionName == null)
            return null;

        return HighlightingManager.Instance.GetDefinition(definitionName);
    }

    public void Dispose()
    {
        _editor = null;
    }
}
