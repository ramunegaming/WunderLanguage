# Source samples

Representative files from the private engine, published to show the
shape of the code (contract -> registry -> pack):

- **`IPack.cs`** — the pack contract every game implements: content
  members, fixup hooks, title handling, calibration, and the interface
  defaults that keep an unimplemented path on the universal baseline.
- **`PackRegistry.cs`** — window-title routing: separator-folded tokens
  resolve a running game to its pack, and unknown titles deliberately
  fall back to universals-only (never a wrong-pack guess).
- **`Persona4Pack.cs`** — a structure-only pack skeleton (the newest
  game's pack): every member mirrors the neutral baseline, zero
  declared content. Per-game content is measured from live corpora and
  stays private — this file is the empty shell that gets filled.

These compile as part of the full solution; here they are for reading
only. The capture, OCR, and translation pipeline they plug into is not
published.
