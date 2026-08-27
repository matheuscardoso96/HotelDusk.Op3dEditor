# v2.8 - Real per-entry StartDelay

The v2.7 "Earlier/Later" behavior was removed because changing
`FramesPerSegment` changes reveal speed, not true word order. All entries use
the same global animation frame counter and therefore reveal in parallel.

v2.8 adds a real per-entry delay without changing the 0x20-byte entry size.

## Timing encoding at +0x0A

```text
u16 packedTiming

bits  0..7  = RevealInterval (1..255)
bits  8..15 = StartDelay     (0..255)
```

Original ROM entries remain compatible:

```text
30 frames -> 0x001E
               ^^ delay = 0
```

Example translation entry:

```text
RevealInterval = 20
StartDelay     = 40

packed = 0x2814
```

## ARM9 patch

Visual reveal:

```text
0x020ADA40 -> helper at 0x020F4228
localFrame = globalFrame - StartDelay
visible = localFrame / RevealInterval
```

Reveal tick/update for both groups:

```text
0x020AD878 -> helper at 0x020F4240
0x020AD8C8 -> helper at 0x020F4240
```

The update helper suppresses modulo/tick events while localFrame <= 0, then
uses the same delayed local clock as the visual renderer.

The existing 16-reveal patch at 0x020ADA8C / 0x020F4F14 remains installed and
compatible.

The editor installs/upgrades both engine extensions automatically on Save.
