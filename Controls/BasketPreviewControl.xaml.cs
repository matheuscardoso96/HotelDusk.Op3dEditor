using HotelDusk.Op3dEditor.Models;
using HotelDusk.Op3dEditor.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace HotelDusk.Op3dEditor.Controls;

public sealed record BasketPreviewItem(
    Op3dAnimEntry Entry,
    LoadedTexture? Texture,
    BasketScreenSide ScreenSide);

public sealed partial class BasketPreviewControl : UserControl
{
    private const int GameWidth = 192;
    private const int GameHeight = 256;

    // Hotel Dusk is normally held sideways.
    private int _gameRotationDegrees = -90;
    private int _verticalTextureRotationDegrees = -90;
    private bool _showNames;

    public BasketPreviewControl()
    {
        InitializeComponent();
        ApplyCanvasOrientation();
    }

    public void SetGameRotation(int degrees)
    {
        _gameRotationDegrees =
            degrees switch
            {
                > 0 => 90,
                < 0 => -90,
                _ => 0
            };

        ApplyCanvasOrientation();
    }

    public void SetVerticalTextureRotation(int degrees)
    {
        _verticalTextureRotationDegrees =
            degrees >= 0 ? 90 : -90;
    }

    public void SetShowNames(bool showNames) =>
        _showNames = showNames;

    public void Render(
        IReadOnlyList<BasketPreviewItem> items,
        int frame)
    {
        LeftCanvas.Children.Clear();
        RightCanvas.Children.Clear();

        int missingTextures = 0;
        int leftCount = 0;
        int rightCount = 0;

        foreach (var item in items)
        {
            if (item.Texture is null)
            {
                missingTextures++;
                continue;
            }

            var canvas =
                item.ScreenSide == BasketScreenSide.Left
                    ? LeftCanvas
                    : RightCanvas;

            if (item.ScreenSide == BasketScreenSide.Left)
                leftCount++;
            else
                rightCount++;

            DrawEntry(
                canvas,
                item.Entry,
                item.Texture,
                frame);
        }

        FrameText.Text =
            $"Frame {frame} — left: {leftCount} — right: {rightCount}" +
            (missingTextures > 0
                ? $" — {missingTextures} texture(s) missing"
                : string.Empty);
    }

    private void DrawEntry(
        Canvas targetCanvas,
        Op3dAnimEntry entry,
        LoadedTexture texture,
        int frame)
    {
        int visibleSegments =
            AnimationMath.GetVisibleSegmentCount(
                entry,
                frame);

        if (visibleSegments <= 0)
            return;

        int cutIndex =
            Math.Min(
                visibleSegments,
                entry.SegmentCount) - 1;

        if (cutIndex < 0 ||
            cutIndex >= entry.Cuts.Count)
        {
            return;
        }

        double visibleWidth =
            Math.Max(
                0,
                (int)entry.Cuts[cutIndex].Value);

        if (visibleWidth <= 0)
            return;

        int activeCutCount =
            Math.Clamp(
                entry.SegmentCount,
                (short)1,
                (short)16);

        int maxCut = entry.Cuts
            .Take(activeCutCount)
            .Select(c => (int)c.Value)
            .DefaultIfEmpty(0)
            .Max();

        bool verticalSource =
            maxCut > texture.PixelWidth &&
            maxCut <= texture.PixelHeight;

        double logicalWidth =
            verticalSource
                ? texture.PixelHeight
                : texture.PixelWidth;

        logicalWidth =
            Math.Max(
                logicalWidth,
                maxCut);

        double logicalHeight =
            Math.Max(
                1,
                (int)entry.Height);

        visibleWidth =
            Math.Clamp(
                visibleWidth,
                0,
                logicalWidth);

        var revealHost = new Canvas
        {
            Width = logicalWidth,
            Height = logicalHeight,
            Clip = new RectangleGeometry
            {
                Rect = new Rect(
                    0,
                    0,
                    visibleWidth,
                    logicalHeight)
            }
        };

        var image = new Image
        {
            Source = texture.Bitmap,
            Stretch = Stretch.Fill,
            RenderTransformOrigin =
                new Point(0.5, 0.5)
        };

        if (verticalSource)
        {
            image.Width = logicalHeight;
            image.Height = logicalWidth;
            image.RenderTransform =
                new RotateTransform
                {
                    Angle =
                        _verticalTextureRotationDegrees
                };

            Canvas.SetLeft(
                image,
                (logicalWidth - logicalHeight) / 2.0);

            Canvas.SetTop(
                image,
                (logicalHeight - logicalWidth) / 2.0);
        }
        else
        {
            image.Width = logicalWidth;
            image.Height = logicalHeight;

            Canvas.SetLeft(image, 0);
            Canvas.SetTop(image, 0);
        }

        revealHost.Children.Add(image);

        PlaceGameElement(
            targetCanvas,
            revealHost,
            entry.X,
            entry.Y,
            logicalWidth,
            logicalHeight);

        if (_showNames)
        {
            DrawName(
                targetCanvas,
                entry.TextureName,
                entry.X,
                Math.Max(0, entry.Y - 12));
        }
    }

    private void PlaceGameElement(
        Canvas targetCanvas,
        FrameworkElement element,
        double gameX,
        double gameY,
        double gameWidth,
        double gameHeight)
    {
        // Do not rotate the entire screen with RenderTransform: WinUI keeps
        // the original layout slot and clips the rotated content. Instead,
        // transform each element into the target coordinate system.
        switch (_gameRotationDegrees)
        {
            case 90:
                // CW: (x,y,w,h) -> (H-(y+h), x, h, w)
                element.RenderTransform =
                    new RotateTransform
                    {
                        Angle = 90
                    };

                Canvas.SetLeft(
                    element,
                    GameHeight - gameY);

                Canvas.SetTop(
                    element,
                    gameX);
                break;

            case -90:
                // CCW: (x,y,w,h) -> (y, W-(x+w), h, w)
                element.RenderTransform =
                    new RotateTransform
                    {
                        Angle = -90
                    };

                Canvas.SetLeft(
                    element,
                    gameY);

                Canvas.SetTop(
                    element,
                    GameWidth - gameX);
                break;

            default:
                element.RenderTransform = null;

                Canvas.SetLeft(
                    element,
                    gameX);

                Canvas.SetTop(
                    element,
                    gameY);
                break;
        }

        targetCanvas.Children.Add(element);
    }

    private void DrawName(
        Canvas targetCanvas,
        string text,
        double gameX,
        double gameY)
    {
        var label = new Border
        {
            Background =
                new SolidColorBrush(
                    Windows.UI.Color.FromArgb(
                        170, 0, 0, 0)),
            Padding = new Thickness(3, 1, 3, 1),
            Child = new TextBlock
            {
                Text = text,
                Foreground =
                    new SolidColorBrush(
                        Colors.DeepSkyBlue),
                FontSize = 8
            }
        };

        // Debug labels do not need pixel-perfect rotation; place them in the
        // same screen coordinate system while keeping text readable.
        switch (_gameRotationDegrees)
        {
            case 90:
                Canvas.SetLeft(
                    label,
                    GameHeight - gameY - 40);
                Canvas.SetTop(
                    label,
                    gameX);
                break;

            case -90:
                Canvas.SetLeft(
                    label,
                    gameY);
                Canvas.SetTop(
                    label,
                    Math.Max(0, GameWidth - gameX - 12));
                break;

            default:
                Canvas.SetLeft(label, gameX);
                Canvas.SetTop(label, gameY);
                break;
        }

        targetCanvas.Children.Add(label);
    }

    private void ApplyCanvasOrientation()
    {
        bool sideways =
            _gameRotationDegrees is 90 or -90;

        double width =
            sideways ? GameHeight : GameWidth;

        double height =
            sideways ? GameWidth : GameHeight;

        LeftCanvas.Width = width;
        LeftCanvas.Height = height;

        RightCanvas.Width = width;
        RightCanvas.Height = height;
    }
}
