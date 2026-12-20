# Map Coordinate Tool (Play Mode)

Debug tool for reading tile coordinates while playing `SampleScene`. It is a **development-only** helper: `MapCoordinateOverlay` auto-creates itself when you press **Play** in the Unity editor (or in a Development Build). Normal release builds do not include it. It does not touch gameplay state or the sound system.

## Using it

1. Open `Assets/_Project/Scenes/SampleScene.unity` and press **Play**.
2. The large **MAP COORDINATES** panel appears in the top-left corner of the Game view.
3. Move the mouse over the map: a small tag appears next to the pointer with the **tile under the cursor** (`tile (x, y) · cell`) and the panel shows the same coordinate, its **cell type** (`floor_corridor`, `floor_optional`, `floor_mandatory`, `floor_boss`, `wall`, or `empty`), and the cursor's world position. The readout updates live while hovering; the player does not need to move.
4. Walk Marco around to read **Player tile** (Marco's feet tile) and world position.

The overlay refreshes the hover coordinate from both the Input System mouse device and the OnGUI event stream, and ignores the pointer when it leaves the Game view. If the pointer is over the panel, the cursor-following tag is hidden so it does not cover the buttons.

### Controls

| Input | Action |
| --- | --- |
| `F1` | Show / hide the whole overlay (grid + panel) |
| `F2` | Toggle the 1-tile grid overlay (major lines every 5 and 10 tiles) |
| `F3` | Clear the current rectangle selection |
| Left click | Set corner A, then corner B -> shows the rectangle; a third click starts a new selection |
| Copy buttons | `Copy RectInt(x, y, w, h)` or `Copy player tile` to the system clipboard |

Clicking inside the panel does not change the tile selection.

## Reading the numbers

- **1 tile = 1 world unit = 32 px** (PPU 32). Tile `(x, y)` covers world `x .. x+1`, `y .. y+1`, so the tile under a world position is `(floor(x), floor(y))`.
- The tile coordinate shown is the **tile index** (integer), not the tile center. A room's `RectInt(x, y, w, h)` includes tiles `x .. x+w-1` and `y .. y+h-1`.
- `+Y` is north (up). `x` grows to the east (right).
- Selecting the **top-left** tile of a room and then its **bottom-right** tile gives the exact `RectInt` to use in `MapGrayboxBuilder.cs`:
  - `x` = left tile column
  - `y` = bottom tile row
  - `w` = right column − left column + 1
  - `h` = top row − bottom row + 1

## Gathering coordinates for the new map (v2)

For each room and corridor in `Docs/new propose map/Blackout_Below_Map_v3 (2).png`:

1. Turn on the grid (`F2`) so you can see 1-tile cells and the stronger 5/10-tile lines.
2. Hover a room corner and click it (corner A), then click the opposite corner (corner B).
3. Press **Copy RectInt(x, y, w, h)** and paste the values to me (or write them in the doc).
4. Do the same for every corridor / door gap. For doorways, one tile coordinate plus width/height is enough (for example `L1 at (38, 22), 1 wide x 3 tall`).

Notes:
- The tool reads the **current** scene layout, so coordinates you click now are positions on the current graybox. Use them to map room sizes/relative placement, or rebuild the graybox after each layout pass and re-measure.
- The Game view is roughly 20 tiles wide x 11.25 tiles tall at the default 16:9 1080p window (orthographic size 5.625); scroll/pan the Scene view in edit mode for a bigger overview, or zoom the Game view.
