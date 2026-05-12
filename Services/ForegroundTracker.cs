using System.Drawing;
using System.Windows.Threading;
using StaringOver.Models;
using StaringOver.Native;

namespace StaringOver.Services;

public sealed class ForegroundTracker : IDisposable
{
    private readonly DispatcherTimer _pollTimer;
    private readonly NativeMethods.WinEventProc _eventProc;
    private IntPtr _hook;
    private IntPtr _lastHandle;
    private Rectangle _lastBounds;
    private bool _disposed;

    public event EventHandler<ActiveWindowInfo?>? ActiveWindowChanged;

    public ForegroundTracker()
    {
        _eventProc = HandleWinEvent;
        _pollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(80)
        };
        _pollTimer.Tick += (_, _) => PublishIfChanged();
    }

    public void Start()
    {
        _hook = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _eventProc,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);

        _pollTimer.Start();
        PublishIfChanged(force: true);
    }

    private void HandleWinEvent(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        PublishIfChanged(force: true);
    }

    private void PublishIfChanged(bool force = false)
    {
        var current = WindowInfoService.GetActiveWindow();
        var handle = current?.Handle ?? IntPtr.Zero;
        var bounds = current?.Bounds ?? Rectangle.Empty;

        if (!force && handle == _lastHandle && bounds == _lastBounds)
        {
            return;
        }

        _lastHandle = handle;
        _lastBounds = bounds;
        ActiveWindowChanged?.Invoke(this, current);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pollTimer.Stop();
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_hook);
        }
    }
}
