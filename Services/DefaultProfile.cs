using HotelDusk.Op3dEditor.Models;

namespace HotelDusk.Op3dEditor.Services;

public static class DefaultProfile
{
    public const uint Arm9Base = 0x02004000;

    public static IReadOnlyList<Op3dAnimationTable> CreateTables() =>
    [
        new()
        {
            Name = "Opening 01 - Right (NEW YORK / 5:07 P.M.)",
            RuntimeAddress = 0x020E23CC,
            EntryCount = 2
        },
        new()
        {
            Name = "Opening 01 - Left (FRIDAY / DECEMBER / 24 / 1976)",
            RuntimeAddress = 0x020E240C,
            EntryCount = 4
        },
        new()
        {
            Name = "Opening 05 - Right",
            RuntimeAddress = 0x020E234C,
            EntryCount = 2
        },
        new()
        {
            Name = "Opening 09 - Right",
            RuntimeAddress = 0x020E238C,
            EntryCount = 2
        },
        new()
        {
            Name = "Opening 05/09 - Left",
            RuntimeAddress = 0x020E248C,
            EntryCount = 4
        }
    ];
}
