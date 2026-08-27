using System.Text;

namespace HotelDusk.Op3dEditor.Services;

public sealed class Arm9Image
{
    public Arm9Image(byte[] bytes, uint loadAddress)
    {
        Bytes = bytes;
        LoadAddress = loadAddress;
    }

    public byte[] Bytes { get; }
    public uint LoadAddress { get; }

    public static Arm9Image Load(string path, uint loadAddress) =>
        new(File.ReadAllBytes(path), loadAddress);

    public int RuntimeToOffset(uint runtimeAddress)
    {
        if (runtimeAddress < LoadAddress)
            throw new InvalidDataException(
                $"Address 0x{runtimeAddress:X8} is below ARM9 base 0x{LoadAddress:X8}.");

        var offset = checked((int)(runtimeAddress - LoadAddress));

        if ((uint)offset >= Bytes.Length)
            throw new InvalidDataException(
                $"Address 0x{runtimeAddress:X8} maps outside the ARM9 file.");

        return offset;
    }

    public string TryReadAsciiString(uint runtimeAddress, int maxLength = 128)
    {
        try
        {
            int offset = RuntimeToOffset(runtimeAddress);
            int end = offset;

            while (end < Bytes.Length &&
                   end - offset < maxLength &&
                   Bytes[end] != 0)
            {
                end++;
            }

            return Encoding.ASCII.GetString(Bytes, offset, end - offset);
        }
        catch
        {
            return string.Empty;
        }
    }

    public void SaveAs(string path) =>
        File.WriteAllBytes(path, Bytes);
}
