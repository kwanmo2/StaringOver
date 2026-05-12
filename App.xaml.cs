using StaringOver.Native;
using StaringOver.Models;
using StaringOver.Services;
using WpfApplication = System.Windows.Application;
using StartupEventArgs = System.Windows.StartupEventArgs;
using ExitEventArgs = System.Windows.ExitEventArgs;
using ShutdownMode = System.Windows.ShutdownMode;

namespace StaringOver;

public partial class App : WpfApplication
{
    private Mutex? _singleInstanceMutex;
    private SettingsStore? _settingsStore;
    private OverlayManager? _overlayManager;
    private ForegroundTracker? _foregroundTracker;
    private HotkeyManager? _hotkeyManager;
    private TrayIconManager? _trayIconManager;
    private MainWindow? _settingsWindow;
    private AppSettings? _settings;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        NativeMethods.TryEnablePerMonitorDpiAwareness();

        _singleInstanceMutex = new Mutex(true, @"Local\StaringOver.FocusDimmer", out var ownsMutex);
        if (!ownsMutex)
        {
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _settingsStore = new SettingsStore();
        _settings = _settingsStore.Load();

        _overlayManager = new OverlayManager(_settings);
        _foregroundTracker = new ForegroundTracker();
        _hotkeyManager = new HotkeyManager();
        _trayIconManager = new TrayIconManager(_settings, _settingsStore);

        _trayIconManager.ToggleRequested += (_, _) =>
        {
            _settings.IsEnabled = !_settings.IsEnabled;
            _settingsStore.Save(_settings);
            _overlayManager.ApplySettings(_settings);
            _trayIconManager.Refresh();
        };

        _trayIconManager.SettingsRequested += (_, _) => ShowSettingsWindow();
        _trayIconManager.SettingsChanged += (_, updatedSettings) =>
        {
            ApplySettings(updatedSettings);
        };
        _trayIconManager.ExitRequested += (_, _) => Shutdown();

        _hotkeyManager.ToggleRequested += (_, _) => _trayIconManager.RequestToggle();
        _hotkeyManager.RegistrationStatusChanged += (_, status) => _settingsWindow?.SetHotkeyRegistrationStatus(status);
        _hotkeyManager.Start(_settings);

        _foregroundTracker.ActiveWindowChanged += (_, windowInfo) => _overlayManager.Update(windowInfo);
        _foregroundTracker.Start();
        _overlayManager.Start();
    }

    private void ShowSettingsWindow()
    {
        if (_settingsStore is null || _overlayManager is null || _trayIconManager is null || _hotkeyManager is null)
        {
            return;
        }

        if (_settingsWindow is null)
        {
            _settings = _settingsStore.Load();
            _settingsWindow = new MainWindow(_settings, _hotkeyManager.CurrentStatus);
            _settingsWindow.SettingsChanged += (_, settings) =>
            {
                ApplySettings(settings);
            };
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }

        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void ApplySettings(AppSettings settings)
    {
        if (_settingsStore is null || _overlayManager is null || _trayIconManager is null || _hotkeyManager is null)
        {
            return;
        }

        _settings = settings.Clone();
        _settingsStore.Save(_settings);
        _overlayManager.ApplySettings(_settings);
        _trayIconManager.UpdateSettings(_settings);
        var status = _hotkeyManager.ApplySettings(_settings);
        _settingsWindow?.SetHotkeyRegistrationStatus(status);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _foregroundTracker?.Dispose();
        _hotkeyManager?.Dispose();
        _overlayManager?.Dispose();
        _trayIconManager?.Dispose();
        _singleInstanceMutex?.Dispose();

        base.OnExit(e);
    }
}
