using System.Drawing;
using StaringOver.Models;
using WinForms = System.Windows.Forms;

namespace StaringOver.Services;

public sealed class TrayIconManager : IDisposable
{
    private readonly SettingsStore _settingsStore;
    private readonly Icon _icon;
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ToolStripMenuItem _toggleItem;
    private readonly WinForms.ToolStripMenuItem _startupItem;
    private readonly List<WinForms.ToolStripMenuItem> _opacityItems = [];
    private readonly List<WinForms.ToolStripMenuItem> _modeItems = [];
    private AppSettings _settings;
    private bool _disposed;

    public event EventHandler? ToggleRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler<AppSettings>? SettingsChanged;
    public event EventHandler? ExitRequested;

    public TrayIconManager(AppSettings settings, SettingsStore settingsStore)
    {
        _settings = settings;
        _settingsStore = settingsStore;

        _toggleItem = new WinForms.ToolStripMenuItem("Enabled", null, (_, _) => RequestToggle())
        {
            CheckOnClick = false
        };
        _startupItem = new WinForms.ToolStripMenuItem("Launch at login", null, (_, _) => ToggleStartup())
        {
            CheckOnClick = false
        };

        var opacityMenu = new WinForms.ToolStripMenuItem("Dimming intensity");
        AddOpacityItem(opacityMenu, "Soft (20%)", 0.20);
        AddOpacityItem(opacityMenu, "Default (35%)", 0.35);
        AddOpacityItem(opacityMenu, "Strong (50%)", 0.50);
        AddOpacityItem(opacityMenu, "Deep (70%)", 0.70);

        var modeMenu = new WinForms.ToolStripMenuItem("Dimming mode");
        AddModeItem(modeMenu, "Solid", DimmingMode.Solid);
        AddModeItem(modeMenu, "Frosted Glass", DimmingMode.FrostedGlass);
        AddModeItem(modeMenu, "Liquid Glass", DimmingMode.LiquidGlass);

        var contextMenu = new WinForms.ContextMenuStrip();
        contextMenu.Items.Add(_toggleItem);
        contextMenu.Items.Add(modeMenu);
        contextMenu.Items.Add(opacityMenu);
        contextMenu.Items.Add(_startupItem);
        contextMenu.Items.Add(new WinForms.ToolStripSeparator());
        contextMenu.Items.Add("Settings...", null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty));
        contextMenu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _icon = LoadIcon();
        _notifyIcon = new WinForms.NotifyIcon
        {
            ContextMenuStrip = contextMenu,
            Icon = _icon,
            Text = "StaringOver Focus Dimmer",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        Refresh();
    }

    public void RequestToggle()
    {
        ToggleRequested?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        Refresh();
    }

    public void Refresh()
    {
        _toggleItem.Checked = _settings.IsEnabled;
        _toggleItem.Text = _settings.IsEnabled ? "Enabled" : "Disabled";
        _startupItem.Checked = _settings.LaunchAtLogin;
        _notifyIcon.Text = _settings.IsEnabled
            ? "StaringOver Focus Dimmer: Enabled"
            : "StaringOver Focus Dimmer: Disabled";

        foreach (var item in _opacityItems)
        {
            item.Checked = item.Tag is double value && Math.Abs(value - _settings.DimmingOpacity) < 0.01;
        }

        foreach (var item in _modeItems)
        {
            item.Checked = item.Tag is DimmingMode mode && mode == _settings.DimmingMode;
        }
    }

    private void ToggleStartup()
    {
        _settings.LaunchAtLogin = !_settings.LaunchAtLogin;
        _settingsStore.Save(_settings);
        Refresh();
    }

    private void AddOpacityItem(WinForms.ToolStripMenuItem menu, string text, double opacity)
    {
        var item = new WinForms.ToolStripMenuItem(text, null, (_, _) =>
        {
            _settings.DimmingOpacity = opacity;
            _settingsStore.Save(_settings);
            Refresh();
            SettingsChanged?.Invoke(this, _settings);
        })
        {
            Tag = opacity
        };
        _opacityItems.Add(item);
        menu.DropDownItems.Add(item);
    }

    private void AddModeItem(WinForms.ToolStripMenuItem menu, string text, DimmingMode mode)
    {
        var item = new WinForms.ToolStripMenuItem(text, null, (_, _) =>
        {
            _settings.DimmingMode = mode;
            _settingsStore.Save(_settings);
            Refresh();
            SettingsChanged?.Invoke(this, _settings);
        })
        {
            Tag = mode
        };
        _modeItems.Add(item);
        menu.DropDownItems.Add(item);
    }

    private static Icon LoadIcon()
    {
        var resourceInfo = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/StaringOver.ico", UriKind.Absolute));

        if (resourceInfo?.Stream is null)
        {
            return (Icon)SystemIcons.Application.Clone();
        }

        using var icon = new Icon(resourceInfo.Stream);
        return (Icon)icon.Clone();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
    }
}
