# v2.9 - Animation Basket

Adds a basket/scene-preview workflow for reproducing Hotel Dusk's OP3D
composition where every entry shares the same global animation clock.

## Workflow

1. Select any entry in an Animation Table.
2. Click `+ Selected`, or add the whole current table with `+ Entire table`.
3. Switch to another table and add more entries.
4. Click `Basket preview`.
5. `Play basket` advances one global frame counter for every basket item.

This makes it easy to combine, for example:

```text
Opening 01 Left:
  FRIDAY
  DECEMBER
  24
  1976

Opening 01 Right:
  NEW YORK
  5:07 P.M.
```

and preview all six simultaneously.

## Timing

Every basket item uses the same `frame` value.

Each entry independently applies:

```text
localFrame = globalFrame - StartDelay
visibleSegments = localFrame / RevealInterval
```

so the basket preview follows the same parallel-reveal model used in-game.

## Texture rendering

The basket preview renders the actual extracted PNGs, not only destination
rectangles.

For vertically stored WPF textures it automatically detects the reveal axis
and rotates the texture into the horizontal in-game direction. A toolbar
option lets you switch between 90° CCW and 90° CW if an extractor uses the
opposite orientation.

The preview also supports the 192x256 logical OP3D space and optional 90°
DS rotation.
