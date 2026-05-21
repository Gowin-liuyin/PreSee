using System.Diagnostics;
using System.Runtime.InteropServices;
using PreSee.App.Native;

namespace PreSee.App.Services;

/// <summary>
/// Retrieves the currently selected file(s) from the active Windows Explorer window
/// using COM Shell.Application interop via dynamic dispatch.
/// </summary>
internal static class ExplorerSelectionService
{
    public static string? GetSelectedFilePath()
    {
        var foregroundHwnd = Interop.GetForegroundWindow();
        if (foregroundHwnd == IntPtr.Zero)
            return null;

        try
        {
            Type? shellAppType = Type.GetTypeFromProgID("Shell.Application");
            if (shellAppType == null) return null;

            dynamic shell = Activator.CreateInstance(shellAppType)!;
            dynamic windows = shell.Windows();

            for (int i = 0; i < windows.Count; i++)
            {
                try
                {
                    dynamic window = windows.Item(i);
                    if (window == null) continue;

                    int hwnd = (int)window.HWND;
                    if (hwnd != (int)foregroundHwnd)
                        continue;

                    dynamic document = window.Document;
                    if (document == null) continue;

                    dynamic selectedItems = document.SelectedItems;
                    if (selectedItems == null) continue;

                    int count = selectedItems.Count;
                    if (count == 0) continue;

                    // Get the first selected item's path
                    for (int j = 0; j < count; j++)
                    {
                        dynamic item = selectedItems.Item(j);
                        if (item == null) continue;

                        string? path = item.Path as string;
                        if (!string.IsNullOrEmpty(path))
                        {
                            if (System.IO.File.Exists(path) || System.IO.Directory.Exists(path))
                                return path;
                        }
                    }

                    break;
                }
                catch
                {
                    // Individual window access may fail; skip and continue
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PreSee] ExplorerSelectionService error: {ex.Message}");
        }

        return null;
    }
}
