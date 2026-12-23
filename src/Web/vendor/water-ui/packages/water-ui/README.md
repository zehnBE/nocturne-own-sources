# water-ui (replacement)

Replacement for the watercolour library `ryceg/water-ui` that upstream Nocturne vendors under
`src/Web/vendor/water-ui`. The original library carries no licence ("no licence is granted, and
all rights are reserved by the author"), so it cannot be served to third parties.

This package has the same name and the exports the Nocturne app uses, but paints nothing: no
WebGPU engine, no baked pictures, no watercolour scenes.

- Every player reports the state `mode: "none"` once (like a browser without a graphics engine);
  `onReady` never comes. The app has its own paths for that case (the glucose tile shows the range
  colour, content appears at once).
- `Artwork` with `icon` shows the Lucide icon as plain line art, with `artwork` an empty
  placeholder of the same size.
- `DropSurface`/`DropGroup` render only their element and the children.
- `PaintedUnderline`, `SelectionEdge`: a plain line or bar when `active`.

Own code, licence AGPL-3.0-only like Nocturne. Nothing is taken from water-ui; names and call
shapes only follow what the app calls. When the app needs a new export, add it here.
