# v2.6 preview / playback / cut-label fixes

## Right-side destination preview

The previous destination preview incorrectly used a 256x192 coordinate space.

`FUN_02084d54` reveals the actual OP3D coordinate convention:

- destination X is centered around `0x60000` = `96 << 12`
- destination Y is centered around `0x80000` = `128 << 12`

Therefore the logical animation space is **192x256**, matching Hotel Dusk's
sideways presentation. Values such as `Y = 208` are valid and were incorrectly
outside the old 192-pixel-high preview.

The preview now uses 192x256 game coordinates and applies optional CW/CCW
rotation by transforming segment rectangles into a 256x192 view.

## Playback reset

Changing the selected animation or animation table now:

- stops playback
- restores the button text to `Play`
- resets the frame slider to 0

## Optional numbers

A new `Show numbers` checkbox controls both:

- cut numbers over the source texture
- segment numbers in the destination preview

It is off by default.
