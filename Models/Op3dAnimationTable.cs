namespace HotelDusk.Op3dEditor.Models;

public sealed class Op3dAnimationTable
{
    public string Name { get; set; } = string.Empty;
    public uint RuntimeAddress { get; set; }
    public int EntryCount { get; set; }

    public string DisplayName =>
        $"{Name} — 0x{RuntimeAddress:X8} ({EntryCount})";

    public override string ToString() => DisplayName;
}
