using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using StaringOver.Models;
using StaringOver.Native;

namespace StaringOver.Services;

public static class WindowInfoService
{
    private static readonly HashSet<string> ShellClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "DV2ControlHost"
    };

    public static ActiveWindowInfo? GetActiveWindow()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero || IsIgnoredWindow(hwnd))
        {
            return null;
        }

        var bounds = GetWindowBounds(hwnd);
        if (bounds.IsEmpty)
        {
            return null;
        }

        return new ActiveWindowInfo(hwnd, bounds);
    }

    private static bool IsIgnoredWindow(IntPtr hwnd)
    {
        if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
        {
            return true;
        }

        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == Environment.ProcessId)
        {
            return true;
        }

        if (IsDwmCloaked(hwnd))
        {
            return true;
        }

        var className = GetClassName(hwnd);
        if (ShellClasses.Contains(className))
        {
            return true;
        }

        var processName = GetProcessName(processId);
        return processName is "StartMenuExperienceHost" or "ShellExperienceHost";
    }

    private static Rectangle GetWindowBounds(IntPtr hwnd)
    {
        if (NativeMethods.DwmGetWindowAttribute(
                hwnd,
                NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
                out NativeMethods.RECT rect,
                Marshal.SizeOf<NativeMethods.RECT>()) != 0 || rect.IsEmpty)
        {
            NativeMethods.GetWindowRect(hwnd, out rect);
        }

        return rect.IsEmpty
            ? Rectangle.Empty
            : Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    private static bool IsDwmCloaked(IntPtr hwnd)
    {
        return NativeMethods.DwmGetWindowAttribute(
            hwnd,
            NativeMethods.DWMWA_CLOAKED,
            out int cloaked,
            Marshal.SizeOf<int>()) == 0 && cloaked != 0;
    }

    private static string GetClassName(IntPtr hwnd)
    {
        var buffer = new char[256];
        var length = NativeMethods.GetClassName(hwnd, buffer, buffer.Length);
        return length <= 0 ? string.Empty : new string(buffer, 0, length);
    }

    private static string GetProcessName(uint processId)
    {
        try
        {
            return Process.GetProcessById((int)processId).ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }
}
