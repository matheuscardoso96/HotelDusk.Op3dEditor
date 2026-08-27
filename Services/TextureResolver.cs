namespace HotelDusk.Op3dEditor.Services;

public static class TextureResolver
{
    public static string? Resolve(string? folder, string? textureName)
    {
        if (string.IsNullOrWhiteSpace(folder) ||
            !Directory.Exists(folder) ||
            string.IsNullOrWhiteSpace(textureName))
        {
            return null;
        }

        string name = textureName.Trim();

        string[] directCandidates =
        [
            Path.Combine(folder, name),
            Path.Combine(folder, name + ".png"),
            Path.Combine(folder, name + ".c.png")
        ];

        foreach (var candidate in directCandidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }

        string normalized =
            Path.GetFileNameWithoutExtension(
                Path.GetFileNameWithoutExtension(name));

        return Directory
            .EnumerateFiles(folder, "*.png", SearchOption.AllDirectories)
            .FirstOrDefault(path =>
            {
                string file =
                    Path.GetFileNameWithoutExtension(
                        Path.GetFileNameWithoutExtension(path));

                return file.Equals(normalized,
                    StringComparison.OrdinalIgnoreCase) ||
                    file.StartsWith(normalized + ".",
                    StringComparison.OrdinalIgnoreCase);
            });
    }
}
