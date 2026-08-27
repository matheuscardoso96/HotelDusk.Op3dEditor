namespace HotelDusk.Op3dEditor.Services;

/// <summary>
/// Installs the Hotel Dusk OP3D translation extensions while preserving
/// the original 0x20-byte animation-entry stride.
///
/// +0x0A timing encoding:
///   low byte  = reveal interval (1..255)
///   high byte = per-entry start delay (0..255)
///
/// Original ROM data remains compatible because the original high byte is 0.
///
/// Cut encoding:
///   SegmentCount <= 8  -> original 8 x s16 cuts at +0x10..+0x1F
///   SegmentCount 9..16 -> extended 16 x u8 cuts at +0x10..+0x1F
/// </summary>
public sealed class Op3dExtendedRevealPatch
{
    public const int MaxExtendedCuts = 16;

    // Existing 16-cut extension.
    public const uint CutHookAddress = 0x020ADA8C;
    public const uint CutStubAddress = 0x020F4F14;

    // New per-entry StartDelay extension.
    public const uint RenderTimingHookAddress = 0x020ADA40;
    public const uint LeftTimingHookAddress = 0x020AD878;
    public const uint RightTimingHookAddress = 0x020AD8C8;
    public const uint TimingStubAddress = 0x020F4228;
    public const uint SoundTimingStubAddress = 0x020F4240;

    private static readonly byte[] Nop =
    [
        0x00, 0x00, 0xA0, 0xE1 // mov r0,r0
    ];

    // -----------------------------------------------------------------
    // 16 reveal patch
    // -----------------------------------------------------------------

    private static readonly byte[] OriginalCutHookBlock =
    [
        0x00, 0x00, 0x59, 0xE3, // cmp r9,#0
        0x00, 0x30, 0xA0, 0x03, // moveq r3,#0
        0x89, 0x00, 0x8A, 0x10, // addne r0,r10,r9,lsl#1
        0xFE, 0x30, 0xD0, 0x11, // ldrshne r3,[r0,#14]
        0x89, 0x00, 0x8A, 0xE0, // add r0,r10,r9,lsl#1
        0xF0, 0xC1, 0xD0, 0xE1  // ldrsh r12,[r0,#16]
    ];

    // B 0x020F4F14 from 0x020ADA8C.
    private static readonly byte[] CutHookInstruction =
    [
        0x20, 0x1D, 0x01, 0xEA
    ];

    // 0x020F4F14 .. 0x020F4F4F
    private static readonly byte[] CutStub =
    [
        0xF8, 0x00, 0xDA, 0xE1, // ldrsh r0,[r10,#8]
        0x08, 0x00, 0x50, 0xE3, // cmp r0,#8
        0x05, 0x00, 0x00, 0xDA, // ble original_mode
        0x09, 0x00, 0x8A, 0xE0, // add r0,r10,r9
        0x10, 0xC0, 0xD0, 0xE5, // ldrb r12,[r0,#16]
        0x00, 0x00, 0x59, 0xE3, // cmp r9,#0
        0x00, 0x30, 0xA0, 0x03, // moveq r3,#0
        0x0F, 0x30, 0xD0, 0x15, // ldrbne r3,[r0,#15]
        0x04, 0x00, 0x00, 0xEA, // b return
        0x89, 0x00, 0x8A, 0xE0, // original_mode: add r0,r10,r9,lsl#1
        0xF0, 0xC1, 0xD0, 0xE1, // ldrsh r12,[r0,#16]
        0x00, 0x00, 0x59, 0xE3, // cmp r9,#0
        0x00, 0x30, 0xA0, 0x03, // moveq r3,#0
        0xFE, 0x30, 0xD0, 0x11, // ldrshne r3,[r0,#14]
        0xD4, 0xE2, 0xFE, 0xEA  // b 0x020ADAA4
    ];

    // -----------------------------------------------------------------
    // Per-entry start-delay patch
    // -----------------------------------------------------------------

    private static readonly byte[] OriginalRenderTimingBlock =
    [
        0x34, 0x00, 0x9D, 0xE5, // ldr r0,[sp,#0x34]
        0xFA, 0x10, 0xDA, 0xE1, // ldrsh r1,[r10,#10]
        0xF6, 0x00, 0xD0, 0xE1  // ldrsh r0,[r0,#6]
    ];

    // BL 0x020F4228 ; NOP ; NOP
    private static readonly byte[] PatchedRenderTimingBlock =
    [
        0xF8, 0x19, 0x01, 0xEB,
        0x00, 0x00, 0xA0, 0xE1,
        0x00, 0x00, 0xA0, 0xE1
    ];

    private static readonly byte[] OriginalSoundTimingBlock =
    [
        0x89, 0x02, 0x86, 0xE0, // add r0,r6,r9,lsl#5
        0xFA, 0x10, 0xD0, 0xE1, // ldrsh r1,[r0,#10]
        0x07, 0x00, 0xA0, 0xE1  // mov r0,r7
    ];

    // BL 0x020F4240 ; NOP ; NOP
    private static readonly byte[] PatchedLeftSoundTimingBlock =
    [
        0x70, 0x1A, 0x01, 0xEB,
        0x00, 0x00, 0xA0, 0xE1,
        0x00, 0x00, 0xA0, 0xE1
    ];

    // BL 0x020F4240 ; NOP ; NOP
    private static readonly byte[] PatchedRightSoundTimingBlock =
    [
        0x5C, 0x1A, 0x01, 0xEB,
        0x00, 0x00, 0xA0, 0xE1,
        0x00, 0x00, 0xA0, 0xE1
    ];

    // 0x020F4228:
    //   interval = *(u8*)(entry + 0x0A)
    //   delay    = *(u8*)(entry + 0x0B)
    //   local    = globalFrame - delay
    //   return r0=local, r1=interval
    //
    // 0x020F4240:
    //   Same operation for the update/tick loops. For local <= 0,
    //   returns -1 so the modulo test cannot fire before the first reveal.
    private static readonly byte[] TimingStub =
    [
        // Render helper @ 020F4228
        0x34, 0x00, 0x9D, 0xE5, // ldr r0,[sp,#0x34]
        0x0A, 0x10, 0xDA, 0xE5, // ldrb r1,[r10,#0x0A]
        0x0B, 0x20, 0xDA, 0xE5, // ldrb r2,[r10,#0x0B]
        0xF6, 0x00, 0xD0, 0xE1, // ldrsh r0,[r0,#6]
        0x02, 0x00, 0x40, 0xE0, // sub r0,r0,r2
        0x1E, 0xFF, 0x2F, 0xE1, // bx lr

        // Sound/update helper @ 020F4240
        0x89, 0x02, 0x86, 0xE0, // add r0,r6,r9,lsl#5
        0x0A, 0x10, 0xD0, 0xE5, // ldrb r1,[r0,#0x0A]
        0x0B, 0x20, 0xD0, 0xE5, // ldrb r2,[r0,#0x0B]
        0x02, 0x00, 0x47, 0xE0, // sub r0,r7,r2
        0x00, 0x00, 0x50, 0xE3, // cmp r0,#0
        0x00, 0x00, 0xE0, 0xD3, // mvnle r0,#0
        0x1E, 0xFF, 0x2F, 0xE1  // bx lr
    ];

    public PatchState GetState(Arm9Image arm9)
    {
        var cutState = GetCutPatchState(arm9);
        var timingState = GetTimingPatchState(arm9);

        if (cutState == ComponentPatchState.Conflict ||
            timingState == ComponentPatchState.Conflict)
        {
            return PatchState.UnknownOrConflicting;
        }

        if (cutState == ComponentPatchState.Installed &&
            timingState == ComponentPatchState.Installed)
        {
            return PatchState.Installed;
        }

        return PatchState.NotInstalled;
    }

    public void EnsureInstalled(Arm9Image arm9)
    {
        var cutState = GetCutPatchState(arm9);
        var timingState = GetTimingPatchState(arm9);

        if (cutState == ComponentPatchState.Conflict)
        {
            throw new InvalidDataException(
                "The 16-reveal patch location does not match the expected Hotel Dusk USA ARM9.");
        }

        if (timingState == ComponentPatchState.Conflict)
        {
            throw new InvalidDataException(
                "The StartDelay patch location does not match the expected Hotel Dusk USA ARM9.");
        }

        if (cutState == ComponentPatchState.Original)
            InstallCutPatch(arm9);

        if (timingState == ComponentPatchState.Original)
            InstallTimingPatch(arm9);
    }

    private ComponentPatchState GetCutPatchState(Arm9Image arm9)
    {
        int hook = arm9.RuntimeToOffset(CutHookAddress);
        int stub = arm9.RuntimeToOffset(CutStubAddress);

        if (Matches(arm9.Bytes, hook, CutHookInstruction) &&
            Matches(arm9.Bytes, stub, CutStub))
        {
            return ComponentPatchState.Installed;
        }

        if (Matches(arm9.Bytes, hook, OriginalCutHookBlock) &&
            IsAllZero(arm9.Bytes, stub, CutStub.Length))
        {
            return ComponentPatchState.Original;
        }

        return ComponentPatchState.Conflict;
    }

    private ComponentPatchState GetTimingPatchState(Arm9Image arm9)
    {
        int render = arm9.RuntimeToOffset(RenderTimingHookAddress);
        int left = arm9.RuntimeToOffset(LeftTimingHookAddress);
        int right = arm9.RuntimeToOffset(RightTimingHookAddress);
        int stub = arm9.RuntimeToOffset(TimingStubAddress);

        if (Matches(arm9.Bytes, render, PatchedRenderTimingBlock) &&
            Matches(arm9.Bytes, left, PatchedLeftSoundTimingBlock) &&
            Matches(arm9.Bytes, right, PatchedRightSoundTimingBlock) &&
            Matches(arm9.Bytes, stub, TimingStub))
        {
            return ComponentPatchState.Installed;
        }

        if (Matches(arm9.Bytes, render, OriginalRenderTimingBlock) &&
            Matches(arm9.Bytes, left, OriginalSoundTimingBlock) &&
            Matches(arm9.Bytes, right, OriginalSoundTimingBlock) &&
            IsAllZero(arm9.Bytes, stub, TimingStub.Length))
        {
            return ComponentPatchState.Original;
        }

        return ComponentPatchState.Conflict;
    }

    private void InstallCutPatch(Arm9Image arm9)
    {
        int hook = arm9.RuntimeToOffset(CutHookAddress);
        int stub = arm9.RuntimeToOffset(CutStubAddress);

        CutStub.CopyTo(arm9.Bytes.AsSpan(stub, CutStub.Length));
        CutHookInstruction.CopyTo(
            arm9.Bytes.AsSpan(hook, CutHookInstruction.Length));
    }

    private void InstallTimingPatch(Arm9Image arm9)
    {
        int render = arm9.RuntimeToOffset(RenderTimingHookAddress);
        int left = arm9.RuntimeToOffset(LeftTimingHookAddress);
        int right = arm9.RuntimeToOffset(RightTimingHookAddress);
        int stub = arm9.RuntimeToOffset(TimingStubAddress);

        TimingStub.CopyTo(arm9.Bytes.AsSpan(stub, TimingStub.Length));
        PatchedRenderTimingBlock.CopyTo(
            arm9.Bytes.AsSpan(render, PatchedRenderTimingBlock.Length));
        PatchedLeftSoundTimingBlock.CopyTo(
            arm9.Bytes.AsSpan(left, PatchedLeftSoundTimingBlock.Length));
        PatchedRightSoundTimingBlock.CopyTo(
            arm9.Bytes.AsSpan(right, PatchedRightSoundTimingBlock.Length));
    }

    private static bool Matches(
        byte[] data,
        int offset,
        ReadOnlySpan<byte> expected)
    {
        if (offset < 0 || offset + expected.Length > data.Length)
            return false;

        return data.AsSpan(offset, expected.Length).SequenceEqual(expected);
    }

    private static bool IsAllZero(
        byte[] data,
        int offset,
        int length)
    {
        if (offset < 0 || offset + length > data.Length)
            return false;

        for (int i = 0; i < length; i++)
        {
            if (data[offset + i] != 0)
                return false;
        }

        return true;
    }

    private enum ComponentPatchState
    {
        Original,
        Installed,
        Conflict
    }
}

public enum PatchState
{
    NotInstalled,
    Installed,
    UnknownOrConflicting
}
