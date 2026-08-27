using HotelDusk.Op3dEditor.Models;
using HotelDusk.Op3dEditor.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace HotelDusk.Op3dEditor.Controls;

public sealed partial class TextureCutEditor : UserControl
{
    private readonly List<Line> _handles = [];
    private Op3dAnimEntry? _entry;
    private LoadedTexture? _texture;
    private int _dragIndex = -1;
    private bool _verticalAxis;
    private bool _showLabels;

    public TextureCutEditor()
    {
        InitializeComponent();
    }

    public event EventHandler<CutChangedEventArgs>? CutChanged;

    public void SetContext(
        Op3dAnimEntry? entry,
        LoadedTexture? texture)
    {
        _entry = entry;
        _texture = texture;
        TextureImage.Source = texture?.Bitmap;

        if (entry is null || texture is null)
        {
            OverlayCanvas.Children.Clear();
            HintText.Text = "No texture selected.";
            return;
        }

        int maxCut = entry.Cuts
            .Take(Math.Clamp(entry.SegmentCount, (short)1, (short)16))
            .Select(c => (int)c.Value)
            .DefaultIfEmpty(0)
            .Max();

        _verticalAxis =
            maxCut > texture.PixelWidth &&
            maxCut <= texture.PixelHeight;

        int logicalWidth = _verticalAxis
            ? texture.PixelWidth
            : texture.PixelWidth;

        int logicalHeight = _verticalAxis
            ? texture.PixelHeight
            : texture.PixelHeight;

        TextureSurface.Width = Math.Max(1, logicalWidth);
        TextureSurface.Height = Math.Max(1, logicalHeight);

        HintText.Text = _verticalAxis
            ? $"Cut axis: vertical (auto) — {texture.PixelWidth}×{texture.PixelHeight}px"
            : $"Cut axis: horizontal — {texture.PixelWidth}×{texture.PixelHeight}px";

        RebuildHandles();
    }

    public void Refresh()
    {
        RebuildHandles();
    }

    public void SetShowLabels(bool showLabels)
    {
        _showLabels = showLabels;
        RebuildHandles();
    }

    private void RebuildHandles()
    {
        OverlayCanvas.Children.Clear();
        _handles.Clear();

        if (_entry is null || _texture is null)
            return;

        int count = Math.Clamp(_entry.SegmentCount, (short)1, (short)8);

        for (int i = 0; i < count; i++)
        {
            var line = new Line
            {
                Stroke = new SolidColorBrush(Colors.DeepSkyBlue),
                StrokeThickness = 1.5,
                Tag = i
            };

            if (_verticalAxis)
            {
                double y = Math.Clamp(
                    _entry.Cuts[i].Value,
                    0,
                    _texture.PixelHeight);

                line.X1 = 0;
                line.X2 = _texture.PixelWidth;
                line.Y1 = y;
                line.Y2 = y;
            }
            else
            {
                double x = Math.Clamp(
                    _entry.Cuts[i].Value,
                    0,
                    _texture.PixelWidth);

                line.X1 = x;
                line.X2 = x;
                line.Y1 = 0;
                line.Y2 = _texture.PixelHeight;
            }

            line.PointerPressed += Handle_PointerPressed;
            line.PointerMoved += Handle_PointerMoved;
            line.PointerReleased += Handle_PointerReleased;
            line.PointerCaptureLost += Handle_PointerCaptureLost;

            _handles.Add(line);
            OverlayCanvas.Children.Add(line);

            if (_showLabels)
            {
                var labelText = new TextBlock
                {
                    Text = (i + 1).ToString(),
                    FontSize = 8,
                    Foreground = new SolidColorBrush(Colors.White)
                };

                var label = new Border
                {
                    Background = new SolidColorBrush(Colors.Black),
                    Padding = new Thickness(2, 0, 2, 0),
                    Child = labelText
                };

                if (_verticalAxis)
                {
                    Canvas.SetLeft(label, 2);
                    Canvas.SetTop(label, Math.Max(0, line.Y1 - 10));
                }
                else
                {
                    Canvas.SetLeft(label, Math.Max(0, line.X1 - 4));
                    Canvas.SetTop(label, 2);
                }

                OverlayCanvas.Children.Add(label);
            }
        }
    }

    private void Handle_PointerPressed(
        object sender,
        PointerRoutedEventArgs e)
    {
        if (sender is not Line line || line.Tag is not int index)
            return;

        _dragIndex = index;
        line.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void Handle_PointerMoved(
        object sender,
        PointerRoutedEventArgs e)
    {
        if (_dragIndex < 0 ||
            _entry is null ||
            _texture is null)
        {
            return;
        }

        Point p = e.GetCurrentPoint(OverlayCanvas).Position;

        int max = _verticalAxis
            ? _texture.PixelHeight
            : _texture.PixelWidth;

        int value = (int)Math.Round(
            _verticalAxis ? p.Y : p.X);

        value = Math.Clamp(value, 0, max);

        int min = _dragIndex == 0
            ? 0
            : _entry.Cuts[_dragIndex - 1].Value;

        int upper = _dragIndex + 1 < _entry.SegmentCount
            ? _entry.Cuts[_dragIndex + 1].Value
            : max;

        value = Math.Clamp(value, min, upper);

        _entry.Cuts[_dragIndex].Value = (short)value;
        CutChanged?.Invoke(
            this,
            new CutChangedEventArgs(_dragIndex, value));

        RebuildHandles();
        e.Handled = true;
    }

    private void Handle_PointerReleased(
        object sender,
        PointerRoutedEventArgs e)
    {
        if (sender is Line line)
            line.ReleasePointerCapture(e.Pointer);

        _dragIndex = -1;
        e.Handled = true;
    }

    private void Handle_PointerCaptureLost(
        object sender,
        PointerRoutedEventArgs e)
    {
        _dragIndex = -1;
    }

}

public sealed class CutChangedEventArgs(
    int index,
    int value) : EventArgs
{
    public int Index { get; } = index;
    public int Value { get; } = value;
}
