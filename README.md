# Hotel Dusk OP3D Animation Editor

WinUI 3 editor for the `op3d.wpf` opening-animation metadata stored in the
decompressed ARM9 of **Hotel Dusk: Room 215 (USA)**.

## What this first version edits

The editor currently works with the two confirmed tables from the first
opening card:

| Table | Runtime address | Entries |
|---|---:|---:|
| Opening 01 - Right (`NEW YORK`, `5:07 P.M.`) | `0x020E23CC` | 2 |
| Opening 01 - Left (`FRIDAY`, `DECEMBER`, `24`, `1976`) | `0x020E240C` | 4 |

ARM9 load address defaults to `0x02004000`.

Each animation entry is treated as 0x20 bytes:

```text
+00 s16 textureIndex
+02 s16 destinationX
+04 s16 destinationY
+06 s16 height
+08 s16 segmentCount
+0A s16 framesPerSegment
+0C u32 namePointer       (preserved / read-only)
+10 s16 cut[0]
+12 s16 cut[1]
+14 s16 cut[2]
+16 s16 cut[3]
+18 s16 cut[4]
+1A s16 cut[5]
+1C s16 cut[6]
+1E s16 cut[7]
```

The game reveals the texture progressively. For each segment:

```text
sourceStart = segment == 0 ? 0 : cuts[segment - 1]
sourceEnd   = cuts[segment]
width       = sourceEnd - sourceStart

destinationX = X + sourceStart
destinationY = Y
```

The reveal count is approximately:

```text
visibleSegments = clamp(frame / framesPerSegment, 0, segmentCount)
```

## UI

The editor provides:

- ARM9 file picker
- extracted texture-folder picker
- table/entry browser
- automatic `namePointer` -> texture filename resolution
- visual source texture with draggable cut handles
- automatic horizontal/vertical cut-axis detection
- editable X/Y/height/segment count/timing
- 256x192 DS destination preview
- normal / 90° CW / 90° CCW preview rotation
- timeline playback
- source/destination segment inspector
- "Suggest timing" button targeting ~180 frames
- Save As to a patched ARM9 copy

The DS preview intentionally uses destination rectangles in this first version.
The source texture/cuts are rendered from the actual PNG. A later version can
render the cropped texture pixels into the DS preview.

## Build

Requirements:

- Windows 11
- Visual Studio 2022/2026 with .NET desktop / WinUI tooling
- .NET 8 SDK

Open:

```text
HotelDusk.Op3dEditor.sln
```

Restore NuGet packages and build `x64`.

NuGet versions used:

- Microsoft.WindowsAppSDK 2.4.0
- CommunityToolkit.Mvvm 8.4.2

## Workflow

1. Open your **decompressed** `arm9.bin.out`.
2. Select the folder containing extracted `op3d.wpf` textures (`*.png`).
3. Select an animation table.
4. Select an entry such as `01-01L1`.
5. Replace/edit the PNG externally as you already do in your translation tool.
6. Drag the cut handles to the new character/group boundaries.
7. Adjust `Segments`, `Frames / segment`, X/Y/Height if needed.
8. Preview the reveal on the timeline.
9. Save a patched ARM9 with **Save patched ARM9**.

The original ARM9 file is never overwritten automatically.


## 16-reveal ARM9 engine patch

This version can install a verified patch for the supplied USA ARM9.

Verified addresses:

```text
FUN_020ADA00 cut read hook : 0x020ADA8C
code cave                  : 0x020F4F14
return address             : 0x020ADAA4
```

The patch deliberately keeps every OP3D animation entry at **0x20 bytes**.

Compatibility encoding:

```text
segmentCount <= 8:
  original game format
  +10..+1F = 8 x signed 16-bit cuts

segmentCount 9..16:
  translation extension
  +10..+1F = 16 x unsigned 8-bit cuts
```

That means existing English animations continue to be interpreted exactly as
the original game does. Only an entry explicitly changed to 9..16 reveals uses
the new byte-cut interpretation.

The tradeoff is that extended cut positions must fit in `0..255`. This is
suitable for the confirmed OP3D opening textures/tables inspected so far.

The editor validates the original ARM instructions and validates that the
chosen code cave is empty before installing the patch. It refuses to write the
engine patch if the ARM9 does not match the expected layout.
