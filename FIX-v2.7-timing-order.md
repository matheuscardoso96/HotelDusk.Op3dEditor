# v2.7 - Simple timing/order controls

This version uses only the timing field already present in the original
Hotel Dusk OP3D entry. No additional ARM9 engine patch is required.

The game does not have an independent per-entry StartFrame field.

For each entry:

```text
first visible segment ~= FramesPerSegment
full reveal            ~= SegmentCount * FramesPerSegment
```

Therefore:

- smaller `Reveal interval` -> that entry begins revealing earlier
- larger `Reveal interval` -> that entry begins revealing later

The editor now shows:

- First reveal frame
- Approximate complete reveal frame
- `Earlier (-5f)`
- `Later (+5f)`

This is useful for changing the apparent word order in localization while
leaving texture identity and destination coordinates independent.

Important limitation: entries still share the same global animation clock.
With multi-segment words, animations can overlap/interleave. This is the
simple solution that does not require adding a true StartFrame field.
