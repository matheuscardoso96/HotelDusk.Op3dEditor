# v2.10 - Two-screen basket preview

The basket preview previously rendered every item into one shared OP3D canvas.
That is incorrect for Hotel Dusk's opening composition.

The game has two DS screens. With the console held sideways they are presented
as a physical LEFT screen and RIGHT screen.

v2.10 changes the basket preview to:

```text
┌──────────────────────┐   ┌──────────────────────┐
│     LEFT SCREEN      │   │     RIGHT SCREEN     │
│                      │   │                      │
│ Friday               │   │ New York             │
│ December             │   │                      │
│ 24                   │   │             5:07 PM  │
│ 1976                 │   │                      │
└──────────────────────┘   └──────────────────────┘
```

Every basket item now has an explicit `ScreenSide`:

```text
Left
Right
```

When an entry is first added, the editor infers the side from the source table
name (`... Left ...` / `... Right ...`). The side can then be changed manually
with the ComboBox shown on each basket item.

Both screens still use the same global basket frame counter, so playback keeps
the simultaneous in-game reveal behavior.

Default basket orientation is `DS 90° CCW`, matching the sideways Hotel Dusk
layout. The orientation can still be changed from the basket toolbar.
