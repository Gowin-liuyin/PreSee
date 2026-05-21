using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using PreSee.App.Engines;
using System.Runtime.InteropServices;
using PreSee.App.Native;

namespace PreSee.App;

/// <summary>
/// The borderless preview overlay window, styled like macOS Quick Look.
/// </summary>
public partial class PreviewWindow : Window
{
    private string? _currentFilePath;
    private IPreviewEngine? _currentEngine;
    private double _currentZoom = 1.0;
    private bool _closing;
    private DateTime _shownAt;
    private bool _allowDeactivatedClose;

    // Track key state for space-bar toggle (avoid re-trigger on key repeat)
    private bool _spaceWasUp = true;

    public PreviewWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    public static PreviewWindow Create(string filePath)
    {
        var win = new PreviewWindow();
        win.LoadFile(filePath);
        return win;
    }

    public void LoadFile(string filePath)
    {
        _currentFilePath = filePath;
        _currentZoom = 1.0;

        if (!File.Exists(filePath) && !Directory.Exists(filePath))
        {
            ShowFileInfoOnly("File not found");
            return;
        }

        try
        {
            var engine = PreviewEngineFactory.CreateEngine(filePath);
            _currentEngine = engine;

            var content = engine.CreatePreviewContent(filePath);
            ContentHost.Content = content;

            // Title bar info
            FileNameText.Text = Path.GetFileName(filePath);
            FileTypeBadge.Text = Path.GetExtension(filePath).ToUpperInvariant();

            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Exists)
            {
                FileSizeText.Text = FormatFileSize(fileInfo.Length);
                ModifiedText.Text = $"Modified: {fileInfo.LastWriteTime:yyyy-MM-dd HH:mm}";
            }

            if (engine is CodePreviewEngine)
                PageInfoText.Visibility = Visibility.Collapsed;
            else
                PageInfoText.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            ShowFileInfoOnly($"Preview error: {ex.Message}");
            Debug.WriteLine($"[PreSee] Engine error for {filePath}: {ex}");
        }

        PositionOnScreen();
    }

    public void ReloadWithFile(string filePath)
    {
        if (_currentEngine is IDisposable d)
            d.Dispose();

        _currentEngine = null;
        ContentHost.Content = null;
        LoadFile(filePath);
    }

    private void ShowFileInfoOnly(string message)
    {
        FileNameText.Text = _currentFilePath is string p ? Path.GetFileName(p) : "Unknown";
        FileTypeBadge.Text = "";
        FileSizeText.Text = "";
        ModifiedText.Text = message;
    }

    #region Window Positioning

    private void PositionOnScreen()
    {
        // Size the window at 80% of the working area of the current monitor
        if (!Interop.GetCursorPos(out var pt))
            return;

        var monitor = Interop.MonitorFromPoint(pt, Interop.MONITOR_DEFAULTTONEAREST);
        var monitorInfo = new Interop.MONITORINFO { cbSize = Marshal.SizeOf<Interop.MONITORINFO>() };

        if (!Interop.GetMonitorInfo(monitor, ref monitorInfo))
            return;

        var workArea = monitorInfo.rcWork;
        double targetWidth = workArea.Width * 0.75;
        double targetHeight = workArea.Height * 0.82;

        // Clamp to reasonable max
        targetWidth = Math.Min(targetWidth, 1200);
        targetHeight = Math.Min(targetHeight, 900);

        Width = targetWidth;
        Height = targetHeight;

        // Center on the monitor
        Left = workArea.Left + (workArea.Width - targetWidth) / 2;
        Top = workArea.Top + (workArea.Height - targetHeight) / 2;
    }

    #endregion

    #region Window Styling (Mica/Acrylic)

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        // Set tool window style (no taskbar entry) and topmost
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        int style = Interop.GetWindowLong(hwnd, Interop.GWL_EXSTYLE);
        style |= Interop.WS_EX_TOPMOST;
        style &= ~Interop.WS_EX_APPWINDOW;
        Interop.SetWindowLong(hwnd, Interop.GWL_EXSTYLE, style);

        // Apply dark mode backdrop via DWM
        ApplyDarkMode(hwnd);
    }

    private static void ApplyDarkMode(IntPtr hwnd)
    {
        // Use DWM immersive dark mode for the window
        int useImmersiveDarkMode = 1;
        DwmSetWindowAttribute(hwnd, 20, ref useImmersiveDarkMode, sizeof(int));

        // Set dark title bar / border
        int darkBorder = 1;
        DwmSetWindowAttribute(hwnd, 34, ref darkBorder, sizeof(int));
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr,
        ref int attrValue, int attrSize);

    #endregion

    #region Input Handling

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                ClosePreview();
                e.Handled = true;
                break;

            case Key.Space:
                if (_spaceWasUp)
                {
                    _spaceWasUp = false;
                    ClosePreview();
                }
                e.Handled = true;
                break;

            case Key.Up:
                NavigateFile(-1);
                e.Handled = true;
                break;

            case Key.Down:
                NavigateFile(1);
                e.Handled = true;
                break;

            case Key.Left:
                NavigateFile(-1);
                e.Handled = true;
                break;

            case Key.Right:
                NavigateFile(1);
                e.Handled = true;
                break;

            case Key.OemPlus:
            case Key.Add:
                ChangeZoom(0.1);
                e.Handled = true;
                break;

            case Key.OemMinus:
            case Key.Subtract:
                ChangeZoom(-0.1);
                e.Handled = true;
                break;

            case Key.D0:
            case Key.NumPad0:
                _currentZoom = 1.0;
                ApplyZoom();
                e.Handled = true;
                break;
        }
    }

    private void Window_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            _spaceWasUp = true;
        }
    }

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            double delta = e.Delta > 0 ? 0.05 : -0.05;
            ChangeZoom(delta);
            e.Handled = true;
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Focus();
        Keyboard.Focus(this);
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        // Grace period: ignore deactivation for 300ms after showing
        // to avoid closing immediately due to focus transitions
        if (!_closing && _allowDeactivatedClose && (DateTime.UtcNow - _shownAt).TotalMilliseconds > 300)
        {
            ClosePreview();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        ClosePreview();
    }

    #endregion

    #region Navigation & Zoom

    internal void NavigateFile(int direction)
    {
        if (_currentFilePath == null) return;

        try
        {
            var dir = Path.GetDirectoryName(_currentFilePath);
            if (dir == null || !Directory.Exists(dir)) return;

            var files = GetPreviewableFiles(dir);
            if (files.Length == 0) return;

            var currentFile = Path.GetFileName(_currentFilePath);
            int idx = Array.IndexOf(files, currentFile);
            if (idx < 0) idx = 0;

            int newIdx = (idx + direction + files.Length) % files.Length;
            var newPath = Path.Combine(dir, files[newIdx]);
            ReloadWithFile(newPath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PreSee] Navigation error: {ex.Message}");
        }
    }

    private static string[] GetPreviewableFiles(string directory)
    {
        // Get all files in the directory, sorted alphabetically
        try
        {
            return Directory.GetFiles(directory)
                .Select(Path.GetFileName)
                .Where(n => n != null)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToArray()!;
        }
        catch
        {
            return [];
        }
    }

    private void ChangeZoom(double delta)
    {
        _currentZoom = Math.Clamp(_currentZoom + delta, 0.2, 5.0);
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        if (ContentHost.Content is FrameworkElement fe)
        {
            fe.LayoutTransform = new ScaleTransform(_currentZoom, _currentZoom);
        }
    }

    #endregion

    #region Show / Hide

    public void ShowPreview(string filePath)
    {
        if (_closing) return;

        _spaceWasUp = true;
        _allowDeactivatedClose = false;
        _shownAt = DateTime.UtcNow;
        LoadFile(filePath);
        Show();
        Activate();
        Focus();

        // Enable deactivated-close after a short delay
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _allowDeactivatedClose = true;
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    public void ClosePreview()
    {
        if (_closing) return;
        _closing = true;

        _currentEngine?.Dispose();
        _currentEngine = null;

        Hide();
        _closing = false;
    }

    #endregion

    #region Helpers

    private static string FormatFileSize(long bytes)
    {
        return bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024.0):F1} MB",
            _ => $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB"
        };
    }

    #endregion
}
