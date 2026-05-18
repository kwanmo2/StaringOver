using System.Drawing;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using StaringOver.Models;

namespace StaringOver.Services;

public sealed class DimOverlayElement : FrameworkElement
{
    private const double ActiveWindowHoleInsetDip = 1.0;
    private const double ActiveWindowCornerRadiusDip = 8.0;
    private const double LiquidWavePeriodSeconds = 7.0;

    public static readonly DependencyProperty CurrentDimmingOpacityProperty =
        DependencyProperty.Register(
            nameof(CurrentDimmingOpacity),
            typeof(double),
            typeof(DimOverlayElement),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly Rectangle _screenBounds;
    private readonly Stopwatch _liquidClock = new();
    private AppSettings _settings;
    private Rectangle? _activeWindowBounds;
    private bool _isLiquidAnimationActive;
    private double _liquidPhase;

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
            InvalidateVisual();
            return;
        }

        BeginAnimation(
            CurrentDimmingOpacityProperty,
            new DoubleAnimation(previousOpacity, targetOpacity, TimeSpan.FromMilliseconds(_settings.AnimationMilliseconds))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            },
            HandoffBehavior.SnapshotAndReplace);

        UpdateLiquidAnimationState();
        InvalidateVisual();
    }

    public void UpdateActiveWindow(Rectangle? activeWindowBounds)
    {
        _activeWindowBounds = activeWindowBounds;
        InvalidateVisual();
    }

    public void SetRenderingActive(bool isActive)
    {
        _isLiquidAnimationActive = isActive;
        UpdateLiquidAnimationState();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var opacity = Math.Clamp(CurrentDimmingOpacity, 0.0, 0.9);
        if (!_settings.IsEnabled || opacity <= 0)
        {
            return;
        }

        var dimGeometry = GetDimGeometry(new Rect(0, 0, ActualWidth, ActualHeight));
        if (dimGeometry is null || dimGeometry.Bounds.IsEmpty)
        {
            return;
        }

        switch (_settings.DimmingMode)
        {
            case DimmingMode.FrostedGlass:
                DrawFrostedGlass(drawingContext, dimGeometry, opacity);
                break;
            case DimmingMode.LiquidGlass:
                DrawLiquidGlass(drawingContext, dimGeometry, opacity);
                break;
            default:
                DrawSolid(drawingContext, dimGeometry, opacity);
                break;
        }
    }

    private void DrawSolid(DrawingContext drawingContext, Geometry dimGeometry, double opacity)
    {
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(
            (byte)Math.Round(255 * opacity),
            _settings.DimColorRed,
            _settings.DimColorGreen,
            _settings.DimColorBlue));
        brush.Freeze();

        drawingContext.DrawGeometry(brush, null, dimGeometry);
    }

    private void DrawFrostedGlass(DrawingContext drawingContext, Geometry dimGeometry, double opacity)
    {
        DrawSolid(drawingContext, dimGeometry, Math.Min(opacity + 0.08, 0.92));

        var coolTint = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0),
            EndPoint = new System.Windows.Point(1, 1)
        };
        coolTint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(58, 235, 246, 255), 0.0));
        coolTint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(24, 140, 185, 255), 0.46));
        coolTint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(38, 255, 255, 255), 1.0));
        coolTint.Freeze();
        drawingContext.DrawGeometry(coolTint, null, dimGeometry);

        drawingContext.PushOpacity(Math.Min(0.22, opacity * 0.55));
        drawingContext.DrawGeometry(CreateNoiseBrush(), null, dimGeometry);
        drawingContext.Pop();

        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var highlight = new RadialGradientBrush
        {
            Center = new System.Windows.Point(0.30, 0.20),
            GradientOrigin = new System.Windows.Point(0.22, 0.14),
            RadiusX = 0.75,
            RadiusY = 0.65
        };
        highlight.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(50, 255, 255, 255), 0.0));
        highlight.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(14, 255, 255, 255), 0.42));
        highlight.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 255, 255, 255), 1.0));
        highlight.Freeze();

        drawingContext.PushClip(dimGeometry);
        drawingContext.DrawRectangle(highlight, null, bounds);
        drawingContext.Pop();
    }

    private void DrawLiquidGlass(DrawingContext drawingContext, Geometry dimGeometry, double opacity)
    {
        DrawFrostedGlass(drawingContext, dimGeometry, opacity);

        drawingContext.PushClip(dimGeometry);
        DrawLiquidWave(drawingContext, opacity);
        drawingContext.Pop();
    }

    private void DrawLiquidWave(DrawingContext drawingContext, double opacity)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var phase = _liquidPhase * Math.PI * 2.0;
        var bandBrush = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0),
            EndPoint = new System.Windows.Point(1, 0)
        };
        bandBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 255, 255, 255), 0.0));
        bandBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Round(42 * opacity), 255, 255, 255), 0.46));
        bandBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Round(18 * opacity), 120, 190, 255), 0.72));
        bandBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 255, 255, 255), 1.0));
        bandBrush.Freeze();

        var pen = new System.Windows.Media.Pen(bandBrush, Math.Max(26, height * 0.035))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        pen.Freeze();

        for (var band = -1; band < 4; band++)
        {
            var baseY = height * (0.18 + band * 0.24) + Math.Sin(phase + band * 0.9) * 22;
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new System.Windows.Point(-80, baseY), isFilled: false, isClosed: false);
                context.BezierTo(
                    new System.Windows.Point(width * 0.25, baseY - 58 * Math.Sin(phase + band)),
                    new System.Windows.Point(width * 0.62, baseY + 64 * Math.Cos(phase * 0.7 + band)),
                    new System.Windows.Point(width + 80, baseY + 28 * Math.Sin(phase * 1.2 + band)),
                    isStroked: true,
                    isSmoothJoin: true);
            }
            geometry.Freeze();
            drawingContext.DrawGeometry(null, pen, geometry);
        }
    }

    private Geometry? GetDimGeometry(Rect fullBounds)
    {
        var holeGeometry = GetHoleGeometry();
        if (holeGeometry is null || holeGeometry.Bounds.IsEmpty)
        {
            return new RectangleGeometry(fullBounds);
        }

        return new CombinedGeometry(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(fullBounds),
            holeGeometry);
    }

    private void UpdateLiquidAnimationState()
    {
        var shouldAnimate = _isLiquidAnimationActive && _settings.IsEnabled && _settings.DimmingMode == DimmingMode.LiquidGlass;
        if (shouldAnimate && !_liquidClock.IsRunning)
        {
            _liquidClock.Start();
            CompositionTarget.Rendering += OnCompositionRendering;
            return;
        }

        if (!shouldAnimate && _liquidClock.IsRunning)
        {
            CompositionTarget.Rendering -= OnCompositionRendering;
            _liquidClock.Stop();
        }
    }

    private void OnCompositionRendering(object? sender, EventArgs e)
    {
        _liquidPhase = (_liquidClock.Elapsed.TotalSeconds % LiquidWavePeriodSeconds) / LiquidWavePeriodSeconds;
        InvalidateVisual();
    }

    private static DrawingBrush CreateNoiseBrush()
    {
        var drawingGroup = new DrawingGroup();
        using (var context = drawingGroup.Open())
        {
            context.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromArgb(28, 255, 255, 255)), null, new Rect(0, 0, 1, 1));
            context.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromArgb(18, 0, 0, 0)), null, new Rect(2, 1, 1, 1));
            context.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromArgb(14, 255, 255, 255)), null, new Rect(1, 3, 1, 1));
            context.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromArgb(12, 0, 0, 0)), null, new Rect(3, 4, 1, 1));
        }
        drawingGroup.Freeze();

        var brush = new DrawingBrush(drawingGroup)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 5, 5),
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.None
        };
        brush.Freeze();
        return brush;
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
