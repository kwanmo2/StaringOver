using System.Drawing;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using StaringOver.Models;

namespace StaringOver.Services;

public sealed class DimOverlayElement : FrameworkElement
{
    private const double ActiveWindowHoleInsetDip = 1.0;
    private const double ActiveWindowCornerRadiusDip = 8.0;

    public static readonly DependencyProperty CurrentDimmingOpacityProperty =
        DependencyProperty.Register(
            nameof(CurrentDimmingOpacity),
            typeof(double),
            typeof(DimOverlayElement),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly Rectangle _screenBounds;
    private AppSettings _settings;
    private Rectangle? _activeWindowBounds;

    public DimOverlayElement(Rectangle screenBounds, AppSettings settings)
    {
        _screenBounds = screenBounds;
        _settings = settings.Clone();
        CurrentDimmingOpacity = Math.Clamp(settings.DimmingOpacity, 0.0, 0.9);
        IsHitTestVisible = false;
    }

    public double CurrentDimmingOpacity
    {
        get => (double)GetValue(CurrentDimmingOpacityProperty);
        set => SetValue(CurrentDimmingOpacityProperty, value);
    }

    public void ApplySettings(AppSettings settings)
    {
        var previousOpacity = CurrentDimmingOpacity;
        _settings = settings.Clone();
        var targetOpacity = Math.Clamp(_settings.DimmingOpacity, 0.0, 0.9);

        if (_settings.AnimationMilliseconds <= 0)
        {
            BeginAnimation(CurrentDimmingOpacityProperty, null);
            CurrentDimmingOpacity = targetOpacity;
            return;
        }

        BeginAnimation(
            CurrentDimmingOpacityProperty,
            new DoubleAnimation(previousOpacity, targetOpacity, TimeSpan.FromMilliseconds(_settings.AnimationMilliseconds))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);
    }

    public void UpdateActiveWindow(Rectangle? activeWindowBounds)
    {
        _activeWindowBounds = activeWindowBounds;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var opacity = Math.Clamp(CurrentDimmingOpacity, 0.0, 0.9);
        if (!_settings.IsEnabled || opacity <= 0)
        {
            return;
        }

        var brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(
            (byte)Math.Round(255 * opacity),
            _settings.DimColorRed,
            _settings.DimColorGreen,
            _settings.DimColorBlue));
        brush.Freeze();

        var fullBounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var holeGeometry = GetHoleGeometry();
        if (holeGeometry is null || holeGeometry.Bounds.IsEmpty)
        {
            drawingContext.DrawRectangle(brush, null, fullBounds);
            return;
        }

        var dimGeometry = new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(fullBounds),
            holeGeometry);
        drawingContext.DrawGeometry(brush, null, dimGeometry);
    }

    private Geometry? GetHoleGeometry()
    {
        if (_activeWindowBounds is null)
        {
            return null;
        }

        var intersection = Rectangle.Intersect(_screenBounds, _activeWindowBounds.Value);
        if (intersection.IsEmpty)
        {
            return null;
        }

        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget is null)
        {
            return CreateHoleGeometry(new Rect(
                intersection.Left - _screenBounds.Left,
                intersection.Top - _screenBounds.Top,
                intersection.Width,
                intersection.Height));
        }

        var transform = source.CompositionTarget.TransformFromDevice;
        var topLeft = transform.Transform(new System.Windows.Point(
            intersection.Left - _screenBounds.Left,
            intersection.Top - _screenBounds.Top));
        var bottomRight = transform.Transform(new System.Windows.Point(
            intersection.Right - _screenBounds.Left,
            intersection.Bottom - _screenBounds.Top));

        return CreateHoleGeometry(new Rect(topLeft, bottomRight));
    }

    private static Geometry? CreateHoleGeometry(Rect hole)
    {
        if (hole.IsEmpty)
        {
            return null;
        }

        hole.Inflate(-ActiveWindowHoleInsetDip, -ActiveWindowHoleInsetDip);
        if (hole.Width <= 1 || hole.Height <= 1)
        {
            return null;
        }

        return new RectangleGeometry(hole, ActiveWindowCornerRadiusDip, ActiveWindowCornerRadiusDip);
    }
}
