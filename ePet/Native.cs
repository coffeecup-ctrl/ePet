using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace EPet;

/// <summary>Small Win32 helpers for tool-window behaviour and click-through.</summary>
public static class Native
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int index);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, IntPtr processId);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);

    private const int SW_RESTORE = 9;

    /// <summary>
    /// Brings a window to the front even when another app owns the foreground.
    /// Plain <see cref="Window.Activate"/> is blocked by the Windows foreground lock,
    /// which is why the panel used to open behind every other window.
    /// </summary>
    public static void BringToFront(Window window)
    {
        try
        {
            if (window == null) return;

            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;

            ShowWindow(handle, SW_RESTORE);

            var foreground = GetForegroundWindow();
            var foregroundThread = foreground == IntPtr.Zero ? 0u : GetWindowThreadProcessId(foreground, IntPtr.Zero);
            var ourThread = GetWindowThreadProcessId(handle, IntPtr.Zero);

            var attached = false;
            if (foregroundThread != 0 && foregroundThread != ourThread)
                attached = AttachThreadInput(foregroundThread, ourThread, true);

            BringWindowToTop(handle);
            SetForegroundWindow(handle);

            if (attached)
                AttachThreadInput(foregroundThread, ourThread, false);

            // A brief topmost pulse also lifts the window on shells that ignore the call above.
            var wasTopmost = window.Topmost;
            window.Topmost = true;
            window.Topmost = wasTopmost;
            window.Activate();
            window.Focus();
        }
        catch
        {
            // Window activation must never break the app.
        }
    }

    public static Point CursorPosition()
    {
        GetCursorPos(out var point);
        return new Point(point.X, point.Y);
    }

    /// <summary>Asks DWM for the dark (VS Code-like) title bar on Windows 10/11.</summary>
    public static void ApplyDarkTitleBar(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;
            var on = 1;
            DwmSetWindowAttribute(handle, 20, ref on, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
            DwmSetWindowAttribute(handle, 19, ref on, sizeof(int)); // older Windows 10 builds
            // The caption keeps the user's Windows accent colour on purpose.
        }
        catch
        {
            // Non-DWM systems just keep the standard title bar.
        }
    }

    /// <summary>Keeps pet windows out of Alt-Tab.</summary>
    public static void HideFromAltTab(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var style = GetWindowLong(handle, GWL_EXSTYLE);
        SetWindowLong(handle, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }

    /// <summary>Adds or removes WS_EX_TRANSPARENT so clicks pass to the window below.</summary>
    public static void SetClickThrough(Window window, bool enabled)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var style = GetWindowLong(handle, GWL_EXSTYLE);
        style = enabled ? (style | WS_EX_TRANSPARENT) : (style & ~WS_EX_TRANSPARENT);
        SetWindowLong(handle, GWL_EXSTYLE, style);
    }

    /// <summary>Keeps a helper window out of Alt-Tab, clicks and focus.</summary>
    public static void MakeOverlay(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;
            var style = GetWindowLong(handle, GWL_EXSTYLE);
            SetWindowLong(handle, GWL_EXSTYLE,
                style | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
        }
        catch
        {
            // Overlay behaviour is cosmetic.
        }
    }
}
