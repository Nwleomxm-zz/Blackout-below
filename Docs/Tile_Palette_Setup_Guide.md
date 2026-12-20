# Blackout Below — Unity Tile Palette Setup Guide

**Target:** Unity 6000.6.10f1  
**Project:** Blackout Below  
**Tile size:** 32×32 | **PPU:** 32  
**Folder:** `Assets/_Project/Art/Tilemaps/`

---

## 1. Folder Structure (already created)

```
Assets/_Project/Art/Tilemaps/
├── Palettes/        <- Unity Tile Palette assets go here
├── Tiles/           <- Imported & sliced artist PNGs go here
└── RoomPrefabs/     <- Optional: pre-built room template prefabs
```

---

## 2. Automated Setup (recommended)

`Assets/_Project/Editor/MapTileSetup.cs` automates most of this guide.

Menu: **Blackout Below > Tiles > Setup Palettes and Room Templates**

It will:
1. Configure every PNG under `Art/Tilemaps/Tiles/` — Sprite, PPU 32, Point filter, uncompressed, no mipmaps.
2. Auto-slice any sheet whose size is a multiple of 32×32 into named 32×32 sprites.
3. Rebuild the five palette prefabs in `Art/Tilemaps/Palettes/` (real Unity Tile Palette assets).
4. Rebuild the sixteen room template prefabs in `Art/Tilemaps/RoomPrefabs/`, painted with graybox placeholder tiles. Each prefab is `Room_<Name>` with `Grid > Floor + Walls` (Walls: Obstacle layer, TilemapCollider2D + CompositeCollider2D + static Rigidbody2D).

Batch mode:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Noel Ocampo\Blackout below" `
  -executeMethod MapTileSetup.SetupBatch `
  -logFile "Logs\tile-setup.log"
```

To bring the artist's current example tiles into the project:
**Blackout Below > Tiles > Copy Example Tiles From Docs** (copies `Docs/References/example tiles/*.png` into `Art/Tilemaps/Tiles/Example` and configures them).

After the automated pass, the only manual work left is Step D below: drag sliced sprites into each palette and paint the rooms.

---

## 3. Step-by-Step Setup (in Unity Editor)

### Step A: Import artist tiles

1. Copy artist PNGs into `Assets/_Project/Art/Tilemaps/Tiles/<Theme>/`
2. Select each PNG in Project window → Inspector:
   - **Texture Type:** Sprite (2D and UI)
   - **Pixels Per Unit:** 32
   - **Filter Mode:** Point (no filter)
   - **Compression:** None (or high quality)
   - Click **Apply**

### Step B: Slice tiles (if using sprite sheets)

If artist sent a composite sheet:
1. Select the sprite → **Sprite Editor**
2. **Slice** → Grid: Cell Size 32×32
3. Click **Apply**

### Step C: Create Tile Palettes

1. Menu: `Window > 2D > Tile Palette`
2. Click **Create New Palette**
3. Name it (e.g., `Lab_Medical_Palette`), save in `Assets/_Project/Art/Tilemaps/Palettes/`
4. Set **Tilemap Grid:** Rectangular, Cell Size 32×32

Create these 5 palettes:

| Palette Name | Folder Path | Covers |
|--------------|-------------|--------|
| `Corridor_Hub_Palette` | `.../Palettes/` | Hub Corridor, branches |
| `Office_Control_Palette` | `.../Palettes/` | Entrance, Radio, Control Wing, Maintenance Office |
| `Lab_Medical_Palette` | `.../Palettes/` | S4 Lab, Infirmary, S1 Intake & Cooling |
| `Industrial_Generator_Palette` | `.../Palettes/` | S2, Utility, Main Reactor, Ventilation, Workshop |
| `Locker_Decon_Palette` | `.../Palettes/` | Locker Room, Crate Room, Decon Chamber |

### Step D: Populate palettes

Drag sliced tiles from Project window into the active Tile Palette window. Organize by category (floor, wall, door, props) using palette folders or naming prefixes:

- `flr_` = floor tiles
- `wal_` = wall tiles
- `dor_` = door/airlock
- `prp_` = props

---

## 4. Per-Room Tilemap Setup (in Scene)

For each room in the scene, create:

```
<RoomName>/
├── Floor        (Tilemap, no collider)
└── Walls        (Tilemap + TilemapCollider2D + CompositeCollider2D + static Rigidbody2D)
```

**Layer settings:**
- Floor: `Default` or custom `Floor` layer, no collider
- Walls: `Obstacle` layer, with `TilemapCollider2D` merged into `CompositeCollider2D`

**Painting:**
- Select the matching Tile Palette for that room's theme
- Paint floor first, then walls on top
- Use wall tiles on all 4 sides of the room boundary (N, S, E, W — not just north)

---

## 5. Rebuild Graybox (after tiles placed)

Use the existing builder:

```
Blackout Below > Map > Build Graybox Outline
```

Or batch mode:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Noel Ocampo\Blackout below" `
  -executeMethod MapGrayboxBuilder.BuildBatch `
  -logFile "Logs\map-build.log"
```

> ⚠️ The builder deletes and rebuilds `MAP_GRAYBOX` and `MAP_LABELS`. It does **not** touch your manually painted room tilemaps if they are outside those roots.

---

## 6. Replacing Graybox with Final Art

1. Keep graybox `MAP_GRAYBOX` for collision reference
2. Paint final art tiles on separate Tilemaps per room
3. Once verified, delete graybox tiles or disable them
4. Ensure wall colliders still align (same 32×32 grid)

---

## 7. Checklist Before Artist Delivery

- [ ] 5 Tile Palettes created in `Assets/_Project/Art/Tilemaps/Palettes/`
- [ ] Each palette has floor, wall, door, prop tiles
- [ ] All tiles use PPU 32, Point filter
- [ ] Room rects match `Docs/MapOutline.md` exactly
- [ ] Walls have colliders on all 4 sides
