using System.Drawing;
using Microsoft.Win32;
using StaringOver.Models;
using WinForms = System.Windows.Forms;

namespace StaringOver.Services;

public sealed class OverlayManager : IDisposable
{
    private readonly List<FocusOverlayWindow> _windows = [];
    private AppSettings _settings;
    private ActiveWindowInfo? _activeWindow;
    private bool _disposed;

    public OverlayManager(AppSettings settings)
    {
        _settings = settings.Clone();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public void Start()
    {
        RecreateWindows();
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings.Clone();
        foreach (var window in _windows)
        {
            window.ApplySettings(_settings);
        }
        Update(_activeWindow);
    }

    public void Update(ActiveWindowInfo? activeWindow)
    {
        _activeWindow = activeWindow;
        var shouldShow = _settings.IsEnabled && activeWindow is not null;

        foreach (var window in _windows)
        {
            window.Update(activeWindow?.Bounds);
            if (shouldShow)
            {
                window.ShowDimmer();
            }
            else
            {
                window.HideDimmer();
            }
        }
    }

    private void RecreateWindows()
    {
        foreach (var window in _windows)
        {
            window.Close();
        }
        _windows.Clear();

        foreach (var screen in WinForms.Screen.AllScreens)
        {
            var window = new FocusOverlayWindow(screen.Bounds, _settings);
            _windows.Add(window);
        }

        Update(_activeWindow);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        RecreateWindows();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        foreach (var window in _windows)
        {
            window.Close();
        }
        _windows.Clear();
    }
}
