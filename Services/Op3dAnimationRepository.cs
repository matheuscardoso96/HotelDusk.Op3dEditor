using HotelDusk.Op3dEditor.Models;
using System.Buffers.Binary;

namespace HotelDusk.Op3dEditor.Services;

public sealed class Op3dAnimationRepository
{
    public IReadOnlyList<Op3dAnimEntry> ReadTable(
        Arm9Image arm9,
        Op3dAnimationTable table,
        string? texturesFolder)
    {
        var result = new List<Op3dAnimEntry>(table.EntryCount);

        for (int i = 0; i < table.EntryCount; i++)
        {
            uint address = checked(table.RuntimeAddress + (uint)(i * 0x20));
            result.Add(ReadEntry(arm9, address, texturesFolder));
        }

        return result;
    }

    public Op3dAnimEntry ReadEntry(
        Arm9Image arm9,
        uint runtimeAddress,
        string? texturesFolder)
    {
        int offset = arm9.RuntimeToOffset(runtimeAddress);

        if (offset + 0x20 > arm9.Bytes.Length)
            throw new InvalidDataException(
                $"OP3D entry 0x{runtimeAddress:X8} extends past the ARM9.");

        ReadOnlySpan<byte> span = arm9.Bytes.AsSpan(offset, 0x20);

        var entry = new Op3dAnimEntry
        {
            RuntimeAddress = runtimeAddress,
            FileOffset = offset,
            TextureIndex = BinaryPrimitives.ReadInt16LittleEndian(span[0x00..]),
            X = BinaryPrimitives.ReadInt16LittleEndian(span[0x02..]),
            Y = BinaryPrimitives.ReadInt16LittleEndian(span[0x04..]),
            Height = BinaryPrimitives.ReadInt16LittleEndian(span[0x06..]),
            SegmentCount = BinaryPrimitives.ReadInt16LittleEndian(span[0x08..]),
            NamePointer = BinaryPrimitives.ReadUInt32LittleEndian(span[0x0C..])
        };

        ushort packedTiming =
            BinaryPrimitives.ReadUInt16LittleEndian(span[0x0A..]);

        entry.FramesPerSegment = (short)(packedTiming & 0xFF);
        entry.StartDelay = (short)(packedTiming >> 8);

        if (entry.SegmentCount <= 8)
        {
            // Original Hotel Dusk layout: 8 signed 16-bit cut positions.
            for (int i = 0; i < 8; i++)
            {
                entry.Cuts[i].Value =
                    BinaryPrimitives.ReadInt16LittleEndian(
                        span[(0x10 + i * 2)..]);
            }

            for (int i = 8; i < 16; i++)
                entry.Cuts[i].Value = 0;
        }
        else
        {
            // Extended translation patch: the same 16 bytes are interpreted
            // as 16 unsigned 8-bit cut positions.
            for (int i = 0; i < 16; i++)
                entry.Cuts[i].Value = span[0x10 + i];
        }

        entry.TextureName = arm9.TryReadAsciiString(entry.NamePointer);
        entry.TexturePath =
            TextureResolver.Resolve(texturesFolder, entry.TextureName);

        entry.RaiseDerivedProperties();
        return entry;
    }

    public void WriteEntry(Arm9Image arm9, Op3dAnimEntry entry)
    {
        int offset = arm9.RuntimeToOffset(entry.RuntimeAddress);

        if (offset + 0x20 > arm9.Bytes.Length)
            throw new InvalidDataException(
                $"OP3D entry 0x{entry.RuntimeAddress:X8} extends past the ARM9.");

        Span<byte> span = arm9.Bytes.AsSpan(offset, 0x20);

        BinaryPrimitives.WriteInt16LittleEndian(span[0x00..], entry.TextureIndex);
        BinaryPrimitives.WriteInt16LittleEndian(span[0x02..], entry.X);
        BinaryPrimitives.WriteInt16LittleEndian(span[0x04..], entry.Y);
        BinaryPrimitives.WriteInt16LittleEndian(span[0x06..], entry.Height);
        BinaryPrimitives.WriteInt16LittleEndian(span[0x08..], entry.SegmentCount);

        if (entry.FramesPerSegment is < 1 or > 255)
            throw new InvalidDataException("Reveal interval must be in the range 1..255.");

        if (entry.StartDelay is < 0 or > 255)
            throw new InvalidDataException("Start delay must be in the range 0..255.");

        ushort packedTiming = (ushort)(
            (entry.FramesPerSegment & 0xFF) |
            ((entry.StartDelay & 0xFF) << 8));

        BinaryPrimitives.WriteUInt16LittleEndian(span[0x0A..], packedTiming);

        // +0x0C is intentionally preserved: it is the existing name pointer.

        if (entry.SegmentCount <= 8)
        {
            for (int i = 0; i < 8; i++)
            {
                BinaryPrimitives.WriteInt16LittleEndian(
                    span[(0x10 + i * 2)..],
                    entry.Cuts[i].Value);
            }
        }
        else
        {
            if (entry.SegmentCount > 16)
                throw new InvalidDataException("Extended OP3D mode supports at most 16 cuts.");

            // Extended mode stores 16 cuts as bytes in the original 16-byte
            // cut area. This keeps the entry stride at 0x20 bytes.
            for (int i = 0; i < 16; i++)
            {
                int cut = entry.Cuts[i].Value;

                if (cut < 0 || cut > 255)
                {
                    throw new InvalidDataException(
                        $"Cut {i + 1} is {cut}. Extended mode requires cuts in the range 0..255.");
                }

                span[0x10 + i] = (byte)cut;
            }
        }
    }
}
