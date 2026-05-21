using System.Diagnostics;
using System.Windows;
using PreSee.App.Services;

namespace PreSee.App;

public partial class App : Application
{
    private KeyboardHookService? _keyboardHook;
    private PreviewWindow? _previewWindow;
    private TrayIconManager? _trayIcon;
    private bool _isPreviewOpen;
    private Mutex? _singleInstanceMutex;

    private const string AppMutexName = "PreSee_PreviewTool_SingleInstance";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Ensure single instance
        if (!TryAcquireSingleInstance())
        {
            MessageBox.Show("PreSee is already running.", "PreSee",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        InitializeKeyboardHook();
        _trayIcon = new TrayIconManager();
    }

    private bool TryAcquireSingleInstance()
    {
        try
        {
            _singleInstanceMutex = new Mutex(true, AppMutexName, out bool createdNew);
            return createdNew;
        }
        catch
        {
            return true; // If we can't create the mutex, proceed anyway
        }
    }

    private void InitializeKeyboardHook()
    {
        _keyboardHook = new KeyboardHookService();
        _keyboardHook.PreviewRequested += OnPreviewRequested;
        _keyboardHook.DismissRequested += OnDismissRequested;
        _keyboardHook.NavigateUp += OnNavigateUp;
        _keyboardHook.NavigateDown += OnNavigateDown;
        _keyboardHook.Install();
    }

    private void OnPreviewRequested()
    {
        // Must run on UI thread
        Dispatcher.BeginInvoke(() =>
        {
            if (_isPreviewOpen) return;

            var filePath = ExplorerSelectionService.GetSelectedFilePath();
            if (filePath == null) return;

            ShowPreview(filePath);
        });
    }

    private void OnDismissRequested()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_isPreviewOpen)
                ClosePreview();
        });
    }

    private void OnNavigateUp()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_isPreviewOpen)
                _previewWindow?.NavigateFile(-1);
        });
    }

    private void OnNavigateDown()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_isPreviewOpen)
                _previewWindow?.NavigateFile(1);
        });
    }

    private void ShowPreview(string filePath)
    {
        try
        {
            if (_previewWindow == null)
            {
                _previewWindow = new PreviewWindow();
                _previewWindow.Closed += (_, _) =>
                {
                    _previewWindow = null;
                    _isPreviewOpen = false;
                };
            }

            _previewWindow.ShowPreview(filePath);
            _isPreviewOpen = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PreSee] ShowPreview error: {ex}");
        }
    }

    private void ClosePreview()
    {
        try
        {
            _previewWindow?.ClosePreview();
            _isPreviewOpen = false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PreSee] ClosePreview error: {ex}");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _keyboardHook?.Dispose();
        _previewWindow?.Close();
        _trayIcon?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
