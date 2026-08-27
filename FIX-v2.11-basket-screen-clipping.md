# v2.11 - Basket screen clipping fix

Two independent clipping problems were fixed.

## 1. Basket preview only had half of the editor height

The center editor used two `*` rows:

```text
source texture editor  *
...
basket/DS preview      *
```

Even when Basket Preview was selected, the hidden source editor's row still
kept half of the available height.

Basket mode now:

```text
TextureEditorRow = 0
PreviewRow       = *
```

and the source cut editor itself is collapsed. The two-screen preview therefore
gets the entire remaining center workspace.

## 2. WinUI RenderTransform clipping

The previous two-screen control rotated a 192x256 Grid with
`RenderTransform`. WinUI performs layout before RenderTransform, so the rotated
256x192 content could extend outside its original 192x256 layout slot and be
clipped.

The screen itself is no longer rotated.

Instead every rendered animation element is transformed into the selected
coordinate system:

```text
Game 192x256:
  (x, y, w, h)

90 CW:
  (256 - (y + h), x, h, w)

90 CCW:
  (y, 192 - (x + w), h, w)
```

Each screen Canvas changes between:

```text
192 x 256
256 x 192
```

and is then scaled by a Viewbox, so the entire screen always stays visible.
