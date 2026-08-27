using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace HotelDusk.Op3dEditor.Services;

public sealed record LoadedTexture(
    BitmapImage Bitmap,
    int PixelWidth,
    int PixelHeight,
    string Path);

public sealed class BitmapLoaderService
{
    public async Task<LoadedTexture?> LoadAsync(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        var bitmap = new BitmapImage();

        await using var fileStream = File.OpenRead(path);
        using IRandomAccessStream stream = fileStream.AsRandomAccessStream();

        await bitmap.SetSourceAsync(stream);

        return new LoadedTexture(
            bitmap,
            bitmap.PixelWidth,
            bitmap.PixelHeight,
            path);
    }
}
