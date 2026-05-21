using System.IO;
using PreSee.App.Engines;

namespace PreSee.App.Engines;

internal static class PreviewEngineFactory
{
    private static readonly Dictionary<string, Func<IPreviewEngine>> EngineMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // Code files - syntax highlighting
        [".cs"]     = () => new CodePreviewEngine(),
        [".py"]     = () => new CodePreviewEngine(),
        [".js"]     = () => new CodePreviewEngine(),
        [".ts"]     = () => new CodePreviewEngine(),
        [".jsx"]    = () => new CodePreviewEngine(),
        [".tsx"]    = () => new CodePreviewEngine(),
        [".go"]     = () => new CodePreviewEngine(),
        [".rs"]     = () => new CodePreviewEngine(),
        [".java"]   = () => new CodePreviewEngine(),
        [".kt"]     = () => new CodePreviewEngine(),
        [".kts"]    = () => new CodePreviewEngine(),
        [".swift"]  = () => new CodePreviewEngine(),
        [".cpp"]    = () => new CodePreviewEngine(),
        [".cc"]     = () => new CodePreviewEngine(),
        [".cxx"]    = () => new CodePreviewEngine(),
        [".c"]      = () => new CodePreviewEngine(),
        [".h"]      = () => new CodePreviewEngine(),
        [".hpp"]    = () => new CodePreviewEngine(),
        [".html"]   = () => new CodePreviewEngine(),
        [".htm"]    = () => new CodePreviewEngine(),
        [".css"]    = () => new CodePreviewEngine(),
        [".scss"]   = () => new CodePreviewEngine(),
        [".less"]   = () => new CodePreviewEngine(),
        [".json"]   = () => new CodePreviewEngine(),
        [".xml"]    = () => new CodePreviewEngine(),
        [".yaml"]   = () => new CodePreviewEngine(),
        [".yml"]    = () => new CodePreviewEngine(),
        [".toml"]   = () => new CodePreviewEngine(),
        [".ini"]    = () => new CodePreviewEngine(),
        [".cfg"]    = () => new CodePreviewEngine(),
        [".sh"]     = () => new CodePreviewEngine(),
        [".bash"]   = () => new CodePreviewEngine(),
        [".zsh"]    = () => new CodePreviewEngine(),
        [".ps1"]    = () => new CodePreviewEngine(),
        [".sql"]    = () => new CodePreviewEngine(),
        [".rb"]     = () => new CodePreviewEngine(),
        [".php"]    = () => new CodePreviewEngine(),
        [".dart"]   = () => new CodePreviewEngine(),
        [".lua"]    = () => new CodePreviewEngine(),
        [".r"]      = () => new CodePreviewEngine(),
        [".m"]      = () => new CodePreviewEngine(),
        [".mm"]     = () => new CodePreviewEngine(),
        [".scala"]  = () => new CodePreviewEngine(),
        [".clj"]    = () => new CodePreviewEngine(),
        [".cljs"]   = () => new CodePreviewEngine(),
        [".edn"]    = () => new CodePreviewEngine(),
        [".erl"]    = () => new CodePreviewEngine(),
        [".ex"]     = () => new CodePreviewEngine(),
        [".exs"]    = () => new CodePreviewEngine(),
        [".hs"]     = () => new CodePreviewEngine(),
        [".fsx"]    = () => new CodePreviewEngine(),
        [".fs"]     = () => new CodePreviewEngine(),
        [".vb"]     = () => new CodePreviewEngine(),
        [".groovy"] = () => new CodePreviewEngine(),
        [".gradle"] = () => new CodePreviewEngine(),
        [".makefile"] = () => new CodePreviewEngine(),
        [".dockerfile"] = () => new CodePreviewEngine(),
        [".cmake"]  = () => new CodePreviewEngine(),
        [".patch"]  = () => new CodePreviewEngine(),
        [".diff"]   = () => new CodePreviewEngine(),
        [".sln"]    = () => new CodePreviewEngine(),
        [".csproj"] = () => new CodePreviewEngine(),
        [".fsproj"] = () => new CodePreviewEngine(),
        [".props"]  = () => new CodePreviewEngine(),
        [".targets"] = () => new CodePreviewEngine(),
        [".proto"]  = () => new CodePreviewEngine(),
        [".graphql"] = () => new CodePreviewEngine(),
        [".vue"]    = () => new CodePreviewEngine(),
        [".svelte"] = () => new CodePreviewEngine(),
        [".astro"]  = () => new CodePreviewEngine(),

        // Markdown
        [".md"]      = () => new MarkdownPreviewEngine(),
        [".markdown"] = () => new MarkdownPreviewEngine(),
        [".mdown"]   = () => new MarkdownPreviewEngine(),
        [".mkdn"]    = () => new MarkdownPreviewEngine(),
        [".mkd"]     = () => new MarkdownPreviewEngine(),
        [".rmd"]     = () => new MarkdownPreviewEngine(),

        // Images
        [".png"]  = () => new ImagePreviewEngine(),
        [".jpg"]  = () => new ImagePreviewEngine(),
        [".jpeg"] = () => new ImagePreviewEngine(),
        [".gif"]  = () => new ImagePreviewEngine(),
        [".bmp"]  = () => new ImagePreviewEngine(),
        [".webp"] = () => new ImagePreviewEngine(),
        [".ico"]  = () => new ImagePreviewEngine(),
        [".tiff"] = () => new ImagePreviewEngine(),
        [".tif"]  = () => new ImagePreviewEngine(),

        // Text
        [".txt"]   = () => new TextPreviewEngine(),
        [".log"]   = () => new TextPreviewEngine(),
        [".csv"]   = () => new CodePreviewEngine(),
        [".env"]   = () => new TextPreviewEngine(),
        [".gitignore"] = () => new TextPreviewEngine(),
        [".editorconfig"] = () => new TextPreviewEngine(),
        [".nuspec"] = () => new TextPreviewEngine(),
        [".license"] = () => new TextPreviewEngine(),
    };

    public static IPreviewEngine CreateEngine(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (string.IsNullOrEmpty(ext))
            ext = Path.GetFileName(filePath); // handle .gitignore etc.

        if (EngineMap.TryGetValue(ext, out var factory))
            return factory();

        // For unknown text-like files, try to detect if they're text
        if (IsLikelyTextFile(filePath))
            return new CodePreviewEngine(); // Will show with basic highlighting

        return new FileInfoEngine();
    }

    private static bool IsLikelyTextFile(string filePath)
    {
        try
        {
            // Check first few KB for null bytes (binary indicator)
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buffer = new byte[Math.Min(fs.Length, 4096)];
            int read = fs.Read(buffer, 0, buffer.Length);
            for (int i = 0; i < read; i++)
            {
                if (buffer[i] == 0)
                    return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
