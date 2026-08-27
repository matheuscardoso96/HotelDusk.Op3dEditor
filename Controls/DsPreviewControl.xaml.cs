using HotelDusk.Op3dEditor.Models;
using HotelDusk.Op3dEditor.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace HotelDusk.Op3dEditor.Controls;

public sealed partial class DsPreviewControl : UserControl
{
    // FUN_02084d54 centers destination X around 96 and Y around 128.
    // Therefore OP3D uses a 192x256 logical coordinate space. Hotel Dusk
    // then presents that space on a DS held sideways.
    private const int GameWidth = 192;
    private const int GameHeight = 256;

    private int _rotationDegrees;
    private bool _showLabels;
    private Op3dAnimEntry? _lastEntry;
    private int _lastFrame;

    public DsPreviewControl()
    {
        InitializeComponent();
        UpdateCanvasSize();
    }

    public void SetRotation(int degrees)
    {
        _rotationDegrees = degrees;
        UpdateCanvasSize();

        if (_lastEntry is not null)
            Render(_lastEntry, _lastFrame);
    }

    public void SetShowLabels(bool showLabels)
    {
        _showLabels = showLabels;

        if (_lastEntry is not null)
            Render(_lastEntry, _lastFrame);
    }

    public void Render(
        Op3dAnimEntry? entry,
        int frame)
    {
        _lastEntry = entry;
        _lastFrame = frame;

        ScreenCanvas.Children.Clear();

        if (entry is null)
        {
            FrameText.Text = "No entry selected.";
            return;
        }

        var segments = AnimationMath.BuildSegments(entry);
        int visible =
            AnimationMath.GetVisibleSegmentCount(entry, frame);

        for (int i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];

            var transformed = TransformRect(
                segment.DestinationX,
                segment.DestinationY,
                Math.Max(1, segment.Width),
                Math.Max(1, segment.Height));

            var rect = new Rectangle
            {
                Width = transformed.Width,
                Height = transformed.Height,
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(
                    i < visible
                        ? Colors.LimeGreen
                        : Colors.DimGray),
                Fill = new SolidColorBrush(
                    i < visible
                        ? Windows.UI.Color.FromArgb(70, 0, 255, 0)
                        : Windows.UI.Color.FromArgb(20, 255, 255, 255))
            };

            Canvas.SetLeft(rect, transformed.X);
            Canvas.SetTop(rect, transformed.Y);
            ScreenCanvas.Children.Add(rect);

            if (_showLabels)
            {
                var label = new TextBlock
                {
                    Text = (i + 1).ToString(),
                    Foreground = new SolidColorBrush(Colors.White),
                    FontSize = 8
                };

                Canvas.SetLeft(label, transformed.X + 2);
                Canvas.SetTop(label, transformed.Y + 1);
                ScreenCanvas.Children.Add(label);
            }
        }

        FrameText.Text =
            $"Frame {frame} — visible segments: {visible}/{entry.SegmentCount} — game space {GameWidth}×{GameHeight}";
    }

    private void UpdateCanvasSize()
    {
        bool sideways = _rotationDegrees is 90 or -90;

        double width = sideways ? GameHeight : GameWidth;
        double height = sideways ? GameWidth : GameHeight;

        RotationHost.Width = width;
        RotationHost.Height = height;
        ScreenCanvas.Width = width;
        ScreenCanvas.Height = height;
    }

    private PreviewRect TransformRect(
        double x,
        double y,
        double width,
        double height)
    {
        return _rotationDegrees switch
        {
            90 => new PreviewRect(
                GameHeight - (y + height),
                x,
                height,
                width),

            -90 => new PreviewRect(
                y,
                GameWidth - (x + width),
                height,
                width),

            _ => new PreviewRect(x, y, width, height)
        };
    }

    private readonly record struct PreviewRect(
        double X,
        double Y,
        double Width,
        double Height);
}
