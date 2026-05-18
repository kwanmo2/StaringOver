using System.Windows;
using System.Windows.Input;
using StaringOver.Models;
using StaringOver.Services;

namespace StaringOver;

public partial class MainWindow : Window
{
    private static readonly DimmingModeOption[] DimmingModeOptions =
    [
        new(DimmingMode.Solid, "Solid"),
        new(DimmingMode.FrostedGlass, "Frosted Glass"),
        new(DimmingMode.LiquidGlass, "Liquid Glass")
    ];

    private readonly AppSettings _settings;
    private bool _isLoading;
    private bool _isCapturingHotkey;

    public event EventHandler<AppSettings>? SettingsChanged;

    public MainWindow(AppSettings settings, HotkeyRegistrationStatus hotkeyStatus)
    {
        InitializeComponent();
        DimmingModeComboBox.ItemsSource = DimmingModeOptions;
        _settings = settings.Clone();
        LoadSettings();
        SetHotkeyRegistrationStatus(hotkeyStatus);
    }

    public void SetHotkeyRegistrationStatus(HotkeyRegistrationStatus status)
    {
        if (HotkeyStatusText is null)
        {
            return;
        }

        HotkeyStatusText.Text = status.ErrorMessage ?? string.Empty;
    }

    private void LoadSettings()
    {
        _isLoading = true;
        EnabledCheckBox.IsChecked = _settings.IsEnabled;
        StartupCheckBox.IsChecked = _settings.LaunchAtLogin;
        HotkeyCheckBox.IsChecked = _settings.HotkeyEnabled;
        DimmingModeComboBox.SelectedItem = DimmingModeOptions.First(option => option.Mode == _settings.DimmingMode);
        IntensitySlider.Value = Math.Round(_settings.DimmingOpacity * 100);
        AnimationSlider.Value = Math.Clamp(_settings.AnimationMilliseconds, 0, 1000);
        UpdateLabels();
        _isLoading = false;
    }

    private void SettingChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        _settings.IsEnabled = EnabledCheckBox.IsChecked == true;
        _settings.LaunchAtLogin = StartupCheckBox.IsChecked == true;
        _settings.HotkeyEnabled = HotkeyCheckBox.IsChecked == true;
        if (DimmingModeComboBox.SelectedItem is DimmingModeOption selectedMode)
        {
            _settings.DimmingMode = selectedMode.Mode;
        }
        _settings.DimmingOpacity = Math.Clamp(IntensitySlider.Value / 100.0, 0.0, 0.8);
        _settings.AnimationMilliseconds = (int)Math.Round(AnimationSlider.Value / 50.0) * 50;
        UpdateLabels();
        SettingsChanged?.Invoke(this, _settings.Clone());
    }

    private void HotkeyButtonClicked(object sender, RoutedEventArgs e)
    {
        if (HotkeyCheckBox.IsChecked != true)
        {
            return;
        }

        _isCapturingHotkey = true;
        HotkeyStatusText.Text = "Press a shortcut...";
        HotkeyButton.Content = "Press shortcut";
        HotkeyButton.Focus();
    }

    private void WindowPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_isCapturingHotkey)
        {
            return;
        }

        e.Handled = true;

        if (e.Key == Key.Escape)
        {
            CancelHotkeyCapture();
            return;
        }

        if (e.Key is Key.Back or Key.Delete)
        {
            _settings.HotkeyEnabled = false;
            HotkeyCheckBox.IsChecked = false;
            FinishHotkeyCapture();
            SettingsChanged?.Invoke(this, _settings.Clone());
            return;
        }

        if (!HotkeyGesture.TryCreateFromKeyEvent(e, out var modifiers, out var virtualKey))
        {
            HotkeyStatusText.Text = "Use at least one modifier and one key.";
            return;
        }

        _settings.HotkeyEnabled = true;
        _settings.HotkeyModifiers = modifiers;
        _settings.HotkeyVirtualKey = virtualKey;
        FinishHotkeyCapture();
        SettingsChanged?.Invoke(this, _settings.Clone());
    }

    private void CancelHotkeyCapture()
    {
        _isCapturingHotkey = false;
        UpdateLabels();
    }

    private void FinishHotkeyCapture()
    {
        _isCapturingHotkey = false;
        UpdateLabels();
    }

    private void UpdateLabels()
    {
        if (IntensityText is not null)
        {
            IntensityText.Text = $"{Math.Round(IntensitySlider.Value)}%";
        }

        if (AnimationText is not null)
        {
            AnimationText.Text = $"{AnimationSlider.Value / 1000.0:0.00} sec";
        }

        if (HotkeyButton is not null)
        {
            HotkeyButton.Content = HotkeyGesture.Format(_settings);
            HotkeyButton.IsEnabled = HotkeyCheckBox.IsChecked == true;
        }

        if (!_isCapturingHotkey && HotkeyStatusText is not null)
        {
            HotkeyStatusText.Text = string.Empty;
        }
    }

    private void CloseClicked(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (System.Windows.Application.Current.Dispatcher.HasShutdownStarted)
        {
            return;
        }

        e.Cancel = true;
        Hide();
    }

    private sealed record DimmingModeOption(DimmingMode Mode, string Label)
    {
        public override string ToString()
        {
            return Label;
        }
    }
}
