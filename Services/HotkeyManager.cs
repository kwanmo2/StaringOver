using System.Runtime.InteropServices;
using System.Windows.Interop;
using StaringOver.Models;
using StaringOver.Native;

namespace StaringOver.Services;

public sealed class HotkeyManager : IDisposable
{
    private const int ToggleHotkeyId = 1;
    private HwndSource? _source;
    private bool _registered;
    private bool _disposed;

    public event EventHandler? ToggleRequested;
    public event EventHandler<HotkeyRegistrationStatus>? RegistrationStatusChanged;

    public HotkeyRegistrationStatus CurrentStatus { get; private set; } = HotkeyRegistrationStatus.Disabled;

    public void Start(AppSettings settings)
    {
        var parameters = new HwndSourceParameters("StaringOverHotkeySink")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0x800000
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
        ApplySettings(settings);
    }

    public HotkeyRegistrationStatus ApplySettings(AppSettings settings)
    {
        if (_source is null)
        {
            CurrentStatus = new HotkeyRegistrationStatus(false, "Hotkey window is not initialized.");
            RegistrationStatusChanged?.Invoke(this, CurrentStatus);
            return CurrentStatus;
        }

        UnregisterCurrentHotkey();

        if (!settings.HotkeyEnabled)
        {
            CurrentStatus = HotkeyRegistrationStatus.Disabled;
            RegistrationStatusChanged?.Invoke(this, CurrentStatus);
            return CurrentStatus;
        }

        if (!HotkeyGesture.IsValid(settings.HotkeyModifiers, settings.HotkeyVirtualKey))
        {
            CurrentStatus = new HotkeyRegistrationStatus(false, "Choose at least one modifier and one key.");
            RegistrationStatusChanged?.Invoke(this, CurrentStatus);
            return CurrentStatus;
        }

        _registered = NativeMethods.RegisterHotKey(
            _source.Handle,
            ToggleHotkeyId,
            settings.HotkeyModifiers | NativeMethods.MOD_NOREPEAT,
            settings.HotkeyVirtualKey);

        CurrentStatus = _registered
            ? HotkeyRegistrationStatus.Registered
            : new HotkeyRegistrationStatus(false, BuildRegistrationError());
        RegistrationStatusChanged?.Invoke(this, CurrentStatus);
        return CurrentStatus;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == ToggleHotkeyId)
        {
            handled = true;
            ToggleRequested?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }

    private void UnregisterCurrentHotkey()
    {
        if (_registered && _source is not null)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, ToggleHotkeyId);
        }

        _registered = false;
    }

    private static string BuildRegistrationError()
    {
        var errorCode = Marshal.GetLastPInvokeError();
        return errorCode == 1409
            ? "Shortcut is already in use."
            : $"Shortcut registration failed. Windows error: {errorCode}.";
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnregisterCurrentHotkey();
        _source?.Dispose();
    }
}
