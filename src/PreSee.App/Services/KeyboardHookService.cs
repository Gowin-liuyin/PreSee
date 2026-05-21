using System.Diagnostics;
using System.Runtime.InteropServices;
using PreSee.App.Native;

namespace PreSee.App.Services;

/// <summary>
/// Low-level global keyboard hook that monitors for space bar presses
/// when Windows Explorer is the foreground window.
/// </summary>
internal class KeyboardHookService : IDisposable
{
    private IntPtr _hookId = IntPtr.Zero;
    private Interop.LowLevelKeyboardProc? _proc;
    private bool _spaceWasDown;
    private bool _disposed;

    public event Action? PreviewRequested;
    public event Action? DismissRequested;
    public event Action? NavigateUp;
    public event Action? NavigateDown;

    public void Install()
    {
        if (_hookId != IntPtr.Zero)
            return;

        _proc = HookCallback;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        if (curModule?.ModuleName is not string moduleName)
            return;

        var moduleHandle = Interop.GetModuleHandle(moduleName);
        _hookId = Interop.SetWindowsHookEx(
            Interop.WH_KEYBOARD_LL, _proc, moduleHandle, 0);

        if (_hookId == IntPtr.Zero)
        {
            var err = Marshal.GetLastWin32Error();
            Debug.WriteLine($"[PreSee] SetWindowsHookEx failed: {err}");
        }
    }

    public void Uninstall()
    {
        if (_hookId == IntPtr.Zero)
            return;

        Interop.UnhookWindowsHookEx(_hookId);
        _hookId = IntPtr.Zero;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            var hookStruct = Marshal.PtrToStructure<Interop.KBDLLHOOKSTRUCT>(lParam);

            switch (msg)
            {
                case Interop.WM_KEYDOWN:
                case Interop.WM_SYSKEYDOWN:
                    HandleKeyDown(hookStruct.vkCode);
                    break;

                case 0x0101: // WM_KEYUP
                case 0x0105: // WM_SYSKEYUP
                    HandleKeyUp(hookStruct.vkCode);
                    break;
            }
        }

        return Interop.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void HandleKeyDown(uint vkCode)
    {
        switch (vkCode)
        {
            case Interop.VK_SPACE:
                if (!_spaceWasDown)
                {
                    _spaceWasDown = true;
                    if (IsExplorerForeground())
                    {
                        PreviewRequested?.Invoke();
                    }
                }
                break;

            case Interop.VK_ESCAPE:
                DismissRequested?.Invoke();
                break;

            case Interop.VK_UP:
                NavigateUp?.Invoke();
                break;

            case Interop.VK_DOWN:
                NavigateDown?.Invoke();
                break;
        }
    }

    private void HandleKeyUp(uint vkCode)
    {
        if (vkCode == Interop.VK_SPACE)
        {
            _spaceWasDown = false;
        }
    }

    private static bool IsExplorerForeground()
    {
        var hwnd = Interop.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return false;

        var sb = new System.Text.StringBuilder(256);
        Interop.GetClassName(hwnd, sb, sb.Capacity);
        var className = sb.ToString();

        return className is "CabinetWClass"
                          or "ExploreWClass"
                          or "Progman"
                          or "WorkerW";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Uninstall();
    }
}
