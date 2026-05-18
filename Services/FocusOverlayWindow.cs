using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using StaringOver.Models;
using StaringOver.Native;

namespace StaringOver.Services;

public sealed class FocusOverlayWindow : Window
{
    private readonly Rectangle _screenBounds;
    private readonly DimOverlayElement _overlayElement;
    private AppSettings _settings;
    private bool _shouldBeVisible;

    public FocusOverlayWindow(Rectangle screenBounds, AppSettings settings)
    {
        _screenBounds = screenBounds;
        _settings = settings.Clone();
        _overlayElement = new DimOverlayElement(screenBounds, settings);

        Content = _overlayElement;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Opacity = 0;
        Left = screenBounds.Left;
        Top = screenBounds.Top;
        Width = screenBounds.Width;
        Height = screenBounds.Height;

        SourceInitialized += OnSourceInitialized;
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings.Clone();
        _overlayElement.ApplySettings(settings);
        _overlayElement.SetRenderingActive(_shouldBeVisible);
    }

    public void Update(Rectangle? activeWindowBounds)
    {
        _overlayElement.UpdateActiveWindow(activeWindowBounds);
    }

    public void ShowDimmer()
    {
        _shouldBeVisible = true;

        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }

        AnimateWindowOpacity(1.0, hideWhenComplete: false);
        _overlayElement.SetRenderingActive(true);
    }

    public void HideDimmer()
    {
        _shouldBeVisible = false;
        _overlayElement.SetRenderingActive(false);

        if (!IsVisible)
        {
            return;
        }

        AnimateWindowOpacity(0.0, hideWhenComplete: true);
    }

    private void AnimateWindowOpacity(double targetOpacity, bool hideWhenComplete)
    {
        if (_settings.AnimationMilliseconds <= 0)
        {
            BeginAnimation(OpacityProperty, null);
            Opacity = targetOpacity;
            if (hideWhenComplete)
            {
                Hide();
            }
            return;
        }

        var animation = new DoubleAnimation(Opacity, targetOpacity, TimeSpan.FromMilliseconds(_settings.AnimationMilliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        if (hideWhenComplete)
        {
            animation.Completed += (_, _) =>
            {
                if (!_shouldBeVisible)
                {
                    Hide();
                }
            };
        }

        BeginAnimation(OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var helper = new WindowInteropHelper(this);
        var hwnd = helper.Handle;

        var source = HwndSource.FromHwnd(hwnd);
        source?.AddHook(WndProc);

        var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_LAYERED
            | NativeMethods.WS_EX_TRANSPARENT
            | NativeMethods.WS_EX_TOOLWINDOW
            | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));

        NativeMethods.SetWindowPos(
            hwnd,
            new IntPtr(NativeMethods.HWND_TOPMOST),
            _screenBounds.Left,
            _screenBounds.Top,
            _screenBounds.Width,
            _screenBounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_NCHITTEST)
        {
            handled = true;
            return new IntPtr(NativeMethods.HTTRANSPARENT);
        }

        return IntPtr.Zero;
    }
}
