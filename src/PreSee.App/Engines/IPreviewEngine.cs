using System.Windows.Controls;

namespace PreSee.App.Engines;

/// <summary>
/// Abstraction over a file-type-specific preview renderer.
/// </summary>
internal interface IPreviewEngine : IDisposable
{
    /// <summary>Create the WPF content that renders the given file.</summary>
    Control CreatePreviewContent(string filePath);

}
