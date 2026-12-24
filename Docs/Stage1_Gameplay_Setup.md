# Stage 1 Gameplay Setup (v3-2 compact map, room + corridor visual walls)

**Scope:** Entrance `(1,1,10,8)` -> west bottom corridor (`y=3..5`) -> Locker Room doorway (north-side stem, `x=16..18`, row `y=6`, single unlocked lower door) -> 3-tile-long corridor-tiled entrance stem (`x=16..18`, `y=6..8`) -> Locker Room `(12,9,10,6)` (`y=9..14`, Crowbar in a locker) -> back to west bottom corridor -> Crate Room `(29,1,10,7)` -> S1 branch (`x=24..26`, `y=6..15`) -> S1 Intake & Cooling `(22,16,16,8)`, Cooling System + Technician Log -> L1 door at `x=21, y=17..19` -> corridor -> S2 Generator Hall `(1,16,14,8)`
**Reference:** `Docs/new propose map/Blackout_Below_Map_v3 (2).png` (v3-2, compact mini version)
**Builder:** `Assets/_Project/Editor/Stage1Builder.cs`
**Scene:** `Assets/_Project/Scenes/SampleScene.unity`
**Sound:** untouched - door/locker/machine scripts expose UnityEvents for the audio owner.

---

## How to build it in Unity

1. Wait for scripts to compile (check the Console for errors).
2. Run **`Blackout Below > Stage 1 > Rebuild Stage 1 (Graybox + Interactables)`**.
   - Rebuilds `MAP_GRAYBOX` / `MAP_LABELS` with the **v3-2 compact mini layout**: Entrance `(1,1,10,8)`, Locker Room `(12,9,10,6)` (north of the west bottom corridor `(11,3,18,3)`), Crate Room `(29,1,10,7)`, S1 Intake & Cooling `(22,16,16,8)`, S2 Generator Hall `(1,16,14,8)`, Infirmary `(15,21,6,5)`, Utility Room `(1,27,10,8)`, Maintenance Office `(12,33,12,5)`, Hub Corridor `(11,27,52,3)`, S3 Control Wing `(13,41,16,6)`, Workshop `(31,35,6,5)`, S4 Lab `(47,41,14,8)`, S5 Radio Room `(49,12,10,8)`, and S6 Main Reactor `(65,16,22,12)` - 14 labeled areas, 6 gates, 45 markers, 6 crates, **1,886 floor cells** (bounds `x=1..86`, `y=1..48`), plus **851 visual wall cells** (31 zones: 18 corridor/Hub + 13 room). The old Ventilation Hall, Decon Chamber, and extra L3 gates are gone.
   - **Visual walls, rooms + corridors:** rooms keep their 3-tile-tall themed north band (bottom row `S`, upper two rows `FILLER`). The Hub Corridor and horizontal corridors get a 3-tile-tall `Corridor_Hub` north band; vertical corridors get a thin 1-tile side wall on each long edge (`E` west, `W` east). Cells over existing floor are skipped (169) and overlap cells go to the earlier zone (35), for **851 wall cells**. `MAP_GRAYBOX/Grid/Walls` has no collider. An invisible `MAP_GRAYBOX/BOUNDARY_COLLISION` root traces the outer floor edge with **122 merged collinear `BoxCollider2D` runs** (61 horizontal + 61 vertical, ~0.2 thick, layer `Obstacle`). Corridors, door stubs, gates, markers, and crates are on the compact v3-2 rects - crate `(18,11)` is inside the Locker Room `y=9..14`.
   - Then builds the Stage 1 objects, the single lower passage door, and fog (passing the visual `Walls` tilemap for wall reveal only).
   - **Run a full Rebuild Stage 1 once** so `SampleScene.unity`, the preview, and the validation report match the compact v3-2 layout with visual walls, and the themed wall assets are regenerated under `Assets/_Project/Art/Graybox/WallArt/`.
   - To rebuild only the Stage 1 roots while keeping the existing graybox: **`Blackout Below > Stage 1 > Build Stage 1 Interactables`** (interactables, single lower door, and `STAGE1_VISIBILITY`; also removes the old L1 slab/standalone Crate Room crowbar and moves the editor-only L1 label). This does **not** apply graybox layout changes - use Rebuild Stage 1 for those.
3. Press **Play**.

---

## What gets created

| Object | Position (world) | Components | Purpose |
|---|---|---|---|
| `STAGE1_INTERACTABLES/Door_L1` | `(21.5, 18.5)` - gate cells `21, 17, 1, 3`, last corridor column flush against S1's left edge (`x=22`) | Trigger on `Interactable`, blocker on `Obstacle`, `Door`, `FogReveal` | Locked until Crowbar; first locked try plays Marco/Mayor dialogue |
| `STAGE1_INTERACTABLES/Door_LockerRoomPassage` | `(17.5, 6.5)` - single-leaf lower door across the south end of the Locker Room stem (`x=16..18`, row `y=6`) | Trigger `3.1 x 3` on `Interactable`, blocker `3 x 1.25` on `Obstacle`, `Door`, `FogReveal` | Unlocked toggle door; starts closed, opens/closes with E; blocks walking + fog LOS while closed |
| `STAGE1_INTERACTABLES/Locker_01 ... Locker_03` | Locker Room north-side bank, x cells `16-18`, center y `13.0` (floor rows `y=12..13`, inside the room's `y=9..14` floor) | Trigger, `Locker`, `FogReveal`, `LowObstacle` blocker | Open lockers; `Locker_02` (x=17) hides the Crowbar |
| `STAGE1_INTERACTABLES/Machine_CoolingSystem` | `(30.0, 19.0)` - in S1 `(22,16,16,8)` (`y=16..23`), at the green machine diamond `(30, 19)` | Trigger, blocker on `Obstacle`, `Machine`, `StatusLight`, `FogReveal` | Press-to-repair placeholder; light turns green |
| `STAGE1_INTERACTABLES/Prop_Desk_CoolingLogs` | `(25.0, 22.0)` - in S1 near the `(25, 22)` `?` marker | `LowObstacle` blocker, sprite, `FogReveal` | Desk prop under the log |
| `STAGE1_INTERACTABLES/Note_TechnicianLog` | `(25.0, 22.05)` | Trigger, `Note`, `FogReveal` | Opens the readable technician log panel |
| `STAGE1_VISIBILITY` | Scene runtime | `FogOfWar` | Smooth line-of-sight fog using the floor tilemap, visual-only `Walls` tilemap, and the `Obstacle` layer |
| `MAP_GRAYBOX/BOUNDARY_COLLISION` | Outer edge of the floor union | 122 merged `BoxCollider2D` runs, layer `Obstacle` | Invisible outer containment + fog ray limit built by `MapGrayboxBuilder` |

Marco gets `PlayerInventory` and `PlayerInteractor` if they are missing.

### Locker Room 3-tile stem + single lower door

- **Layout:** the Entrance `(1, 1, 10, 8)` opens east onto the west bottom corridor `(11, 3, 18, 3)` (floor `y=3..5`), which also reaches the Crate Room `(29, 1, 10, 7)` and (via the north branch `(24, 6, 3, 10)`, rows y=6..15) S1 Intake & Cooling `(22, 16, 16, 8)`. The Locker Room `(12, 9, 10, 6)` sits **north** of that corridor at floor x=12..21, y=9..14. `DoorFloors[0] = (16, 6, 3, 3)` paints the full 3-tile-long stem `x=16..18, y=6..8`: row `y=6` is corridor-tiled doorway floor, and rows `y=7..8` are corridor-tiled entrance stem cells leading to the room floor at `y=9`. The other `DoorFloors` are the two 3-tile-long Maintenance stubs `(13, 30, 3, 3)` and `(19, 30, 3, 3)` (rows y=30..32) below the Maintenance Office `(12, 33, 12, 5)`.
- **Walls around the stem:** visual walls only - no wall colliders flank the stem. The boundary collider runs along the outer floor edge (for example the horizontal run along the corridor's north edge at y=6 on either side of the stem and the vertical runs at x=16 and x=19 for rows y=7..8).
- **Placeholder door art:** `door_locker_passage.png` (96x40 px, 3 x 1.25 world units, PPU 32) is a procedural **single-leaf** lower steel door: one hinged slab, one recessed mid panel, one centered armored slit window, one continuous deadbolt bar, one pull handle near the strike edge, one lock housing with amber status lens, a `LOCKER` stencil across the top beam, a hazard-striped kick band, left-edge hinges, and wear/rust streaks. There is no upper header/lintel sprite and no second leaf.
- **Behavior:** `Door.Configure(..., startLocked: false)` with `SetMotion(new Vector2(0f, 1.25f), 0.35f)`. It starts closed with its `Obstacle` blocker active (blocking movement and fog LOS). Interacting shows **Open door**; opening slides the visual up while fading it out and disables the blocker immediately. Interacting again shows **Close door**; closing restores the sprite/position and re-enables the blocker at the end of the motion. No key item is required, so the Locker Room and Crowbar stay reachable without the Crowbar (matching the L1 radio hint).

### Lockers

- 3 procedurally drawn steel lockers in a single bank along the entrance-side wall (`x=16..18`), each standing fully inside the Locker Room (`y=9..14`) along its north edge, covering floor rows `y=12..13` with center `y=13.0`, so no locker overlaps the stem rows `y=6..8`.
- Each locker has a body (`locker_body.png`), animated door (`locker_door.png`), trigger for interaction, and a `LowObstacle` blocker.
- Interact once -> door slides aside and fades (0.25 s), showing the interior.
- `Locker_02` (x=17) reveals the Crowbar inside; interact again -> **Take Crowbar**. Empty lockers show a short "Empty locker." toast and stop being interactable.
- The standalone `Pickup_Crowbar` in the Crate Room is removed.

### Visual walls + floor + invisible boundary

- **Visual walls:** `MapGrayboxBuilder.BuildWallPlans` creates a `Walls` tilemap under `MAP_GRAYBOX/Grid` (sorting order 2, no collider). Rooms get a 3-tile-tall themed north band (bottom row `S`, two rows above `FILLER`); the Hub and horizontal corridors get a 3-tile-tall `Corridor_Hub` north band; vertical corridors get 1-tile side walls (`E`/`W`). Cells over floor are skipped (169), overlap cells go to the first zone (35) - **851 wall cells** total. No `WALL_DECOR`, no `TilemapCollider2D`, no wall ring. Themed wall art is generated under `Assets/_Project/Art/Graybox/WallArt/` from the restored `Assets/_Project/Editor/WallArt/` scripts.
- **Boundary collider:** `MAP_GRAYBOX/BOUNDARY_COLLISION` holds **122 merged collinear `BoxCollider2D` runs** (61 horizontal + 61 vertical), ~0.2 units thick, layer `Obstacle`, placed immediately outside exposed floor edges. No per-cell invisible blockers; room/corridor junctions have no interior colliders.
- **Fog interaction:** `FogOfWar.Configure` receives the floor tilemap, the visual `Walls` tilemap, and the `Obstacle` layer mask. Wall tiles touching visible floor seed a connected reveal across adjacent wall tiles. The 1,440-ray fan still tests closed door blockers, the L1 blocker, the cooling machine, and the outer boundary colliders, and the smooth floor reveal and `FogReveal` structure cutout behavior are unchanged. Because there are no wall colliders inside the map, rooms are not hidden from one another until entered; props and closed doors still cast soft shadows.

### L1 door + dialogue

- Positioned in the last corridor column `(21, 17..19)` - center `(21.5, 18.5)` - directly against S1's left edge (`x=22`) and spanning the corridor height (`y=17..19`), so the door sprite and `1 x 3` blocker seal the passage between the L1 corridor (`x=15..21, y=17..19`) and S1 `(22,16,16,8)`.
- Trying L1 without the Crowbar (first time) plays:
  1. **MARCO:** "The door is sealed and locked. I can't open it."
  2. **MAYOR - RADIO:** "Try the Locker Room. Find something in there you can use to open it."
- After that, locked attempts without the Crowbar show the toast, and once the Crowbar is in the inventory the prompt becomes **Force open with Crowbar**.
- Forces open permanently: blocker disabled (movement + vision), door slides up and fades.
- The radio-room callback later is intentionally not implemented yet (future Stage 5 content); `Door.onUnlocked` / `Door.onForcedOpen` and the inventory `"crowbar"` item are ready to drive it.

### Layout notes (compact v3-2 room sizes)

- All 13 rooms use the approved compact mini sizes (Entrance 10x8, Locker Room 10x6, Crate Room 10x7, S1 16x8, S2 14x8, Infirmary 6x5, Utility 10x8, Maintenance 12x5, S3 16x6, Workshop 6x5, S4 14x8, S5 10x8, S6 22x12), Hub Corridor stays `(11, 27, 52, 3)`, and all 17 corridors, 3 door stems, gates, markers, and crates are on the compact v3-2 rects.
- S1 Intake & Cooling is `(22, 16, 16, 8)` (floor `y=16..23`), branch corridor `(24, 6, 3, 10)` (rows `y=6..15`). Stage 1 contents stay in place and remain on floor: `Machine_CoolingSystem` at `(30.0, 19.0)`, `Prop_Desk_CoolingLogs` at `(25.0, 22.0)`, `Note_TechnicianLog` at `(25.0, 22.05)`, markers `Machine_S1` at `(30, 19)` and `Item_S1` at `(25, 22)`.
- Locker Room is `(12, 9, 10, 6)` (floor `x=12..21, y=9..14`); the 3 lockers at center `y=13.0`, both item markers, and crate `(18, 11)` stay inside.
- Full validation: 1,886 / 1,886 floor cells reachable, 14 / 14 room centers reachable, 6 gates on floor, 45 markers on floor, 6 crates on floor, 0 errors, 0 warnings. Visual walls: 851 cells across 31 zones, boundary 122 runs.

---

## Controls (Stage 1 playtest)

- **Move:** WASD / left stick (existing `PlayerMovement`)
- **Interact:** `E` / gamepad South
- **Advance dialogue:** `E` / gamepad South - **Close dialogue:** `Esc`
- **Close note:** `E` / `Esc` / gamepad South
- Movement pauses while a note or dialogue is open.
- Coordinate overlay debug keys: `F1` toggle, `F2` cycle mode, `F3` cycle origin; hover updates the tile readout, click selects a tile.

---

## Expected Stage 1 flow

1. Spawn at Entrance `(5, 5)`. The open floor is lit by line of sight from Marco; closed doors, props, and the outer boundary cast soft shadows, and visual wall bands are revealed as you approach floor next to them.
2. Walk east out of the Entrance onto the west bottom corridor (`y=3..5`) to the **Locker Room doorway** (`x=16..18`, on the **north** side of the corridor at row `y=6`). At the doorway, interact with the **single lower `LOCKER` door** at `(17.5, 6.5)` (**Open door**): it slides up while fading, its `Obstacle` blocker disables, and the 3-tile-long corridor-tiled stem (`x=16..18, y=6..8`) opens north into the Locker Room (`y=9..14`). Open lockers (center y=13.0) until you find the **Crowbar** in `Locker_02` (x=17). Interact with the door again to close it (blocker and vision close).
3. Continue east along the bottom corridor to **Crate Room** (or take the north branch `x=24..26, y=6..15` directly up into **S1 Intake & Cooling** at `y=16..23`).
4. Inside S1, repair the **Cooling System** at `(30.0, 19.0)` (status light red -> green) and read the **Technician Log** on the desk at `(25.0, 22.0)`.
5. Try the **L1 door** at S1's west edge (`x=21, y=17..19`):
   - Without Crowbar -> Marco/Mayor dialogue once, then locked toast on later tries.
   - With Crowbar -> prompt `Force open with Crowbar` -> door slides open and the passage through the L1 corridor into **S2 Generator Hall** (corridor opens into S2's east edge at `x=14/15, y=17..19`) is clear.

---

## Scripts

| Script | Folder | Role |
|---|---|---|
| `Interactable` | `Assets/_Project/Scrips/Interactables/` | Abstract base: prompt + interact |
| `Door` | `Assets/_Project/Scrips/Interactables/` | Lockable/toggleable door: optional start-locked state, item requirement, one-shot locked dialogue, configurable open motion, `onUnlocked` / `onForcedOpen` |
| `Locker` | `Assets/_Project/Scrips/Interactables/` | Open door animation, optional hidden item, take item, `onOpened` / `onItemTaken` |
| `Pickup` | `Assets/_Project/Scrips/Interactables/` | Future loose pickups (not used for the Stage 1 crowbar) |
| `Machine` | `Assets/_Project/Scrips/Interactables/` | Repair placeholder, status light, `onRepaired` |
| `Note` | `Assets/_Project/Scrips/Interactables/` | Opens note panel in `PlayerInteractor` |
| `DialogueLine` | `Assets/_Project/Scrips/Dialogue/` | Serializable `{ speaker, text }` line |
| `PlayerInventory` | `Assets/_Project/Scrips/Player/` | Item id set (`HasItem`, `AddItem`, `RemoveItem`) |
| `PlayerInteractor` | `Assets/_Project/Scrips/Player/` | Range detection, E/gamepad input, prompt/toast/note/dialogue IMGUI |
| `FogOfWar` | `Assets/_Project/Scrips/World/` | Smooth line-of-sight fog overlay, floor + wall-band reveal, structure reveal |
| `FogReveal` | `Assets/_Project/Scrips/World/` | Marks doors/machines/lockers/notes/desks to draw whole when visible |
| `MapCoordinateOverlay` | `Assets/_Project/Scrips/Common/` | Play-mode coordinate overlay: larger panel/fonts, hover-updating tile readout, click selection, F1/F2/F3 controls |
| `Stage1Builder` | `Assets/_Project/Editor/` | Builds Stage 1 interactables, passage door, fog setup; cleans legacy Stage 1 roots |
| `MapGrayboxBuilder` | `Assets/_Project/Editor/` | Builds compact v3-2 rooms/corridors/gates/markers/labels + visual walls + invisible boundary collider, preview, validation |
| `WallArtCatalog` / `WallArtTiles` / `WallArtDecor` / `WallArtTileLibrary` | `Assets/_Project/Editor/WallArt/` | Procedural wall-art library |

---

## Visibility notes (smooth fog + visual walls)

- **Floor + Walls tilemaps:** `MAP_GRAYBOX/Grid/Floor` is painted with floor tiles; `MAP_GRAYBOX/Grid/Walls` holds the visual wall cells (no collider). `MAP_GRAYBOX/BOUNDARY_COLLISION` supplies the outer wall for movement and fog rays via 122 thin merged `BoxCollider2D` runs on `Obstacle`.
- **No per-tile fog.** `FogOfWar` builds a runtime mask texture (5 texels per world tile) covering the camera view + 2-tile padding and renders it as one billboard sprite (`FogOverlay`, sorting order 8, below Marco at 10 and above world props). Visibility comes from a 1,440-ray angular fan (`Physics2D.Linecast` against the `Obstacle` layer from Marco). Each texel is then tested in pure math against the ray clearance of its direction -> beyond the first blocker hit = fog, before it = lit. A separable 5-tap blur softens the edge, and bilinear filtering smooths it further.
- The vision origin sits low inside Marco's feet collider (`target.position + (0, 0.15)`), with a fallback to the root if an `Obstacle` ever overlaps it. Hugging the cooling machine or the boundary no longer puts the ray origin inside a blocker and blacks out the whole surroundings.
- Floor cells use the same clearance test (no extra physics queries). The mask is refreshed every ~0.1 s while Marco/camera moves, and every 0.25 s while idle (so opening doors updates the view). It is created at runtime, so the Scene view stays clean.
- **Wall reveal:** `wallTilemap` is the visual `Walls` tilemap. Wall tiles touching visible floor seed a connected reveal across adjacent wall tiles, so themed north bands and side walls are revealed with their room/corridor. Wall tiles are not `Obstacle` colliders, so the ray fan ignores them; closed doors, the L1 blocker, the cooling machine, and the outer boundary still cast shadows.
- **Structures stay whole (Option C):**
  - Doors, machines, lockers, desks, and notes carry `FogReveal`. If any sample point on the structure has clear line of sight - or the first blocker hit belongs to that structure itself - the whole sprite bounds are cut out of the fog mask after the blur so sprites are never sliced in half. If a door/prop blocks the structure completely, its whole sprite stays under the fog.
- `Obstacle` blocks vision (closed L1 door blocker, closed lower passage door blocker, machine blocker, outer boundary colliders). `LowObstacle` (crates, desk, lockers) blocks walking only and does not cast shadows.

---

## Intentionally not included yet

- Sound / noise spikes (owned by Eds); `Door.onForcedOpen`, `Door.onUnlocked`, `Locker.onOpened` / `onItemTaken`, and `Machine.onRepaired` are ready to hook.
- Repair mini-games (GDD 5.3) - Stage 1 uses a single-press placeholder.
- Maintenance note repair instructions - on hold per latest feedback (log text unchanged).
- Radio Room callback dialogue about the crowbar - future stage.
- NPC vision cones and bat AI - `FogOfWar` currently follows the player target only.
- Other gates L2-L4 (still graybox slabs, colliders disabled) and Stage 2+ interactables.
- Removed v3-2 rooms/corridors: Ventilation Hall, Decon Chamber, old `L3_Control_S3`, old `L3_Control_Radio`, and the old S1 <-> Radio corridor - intentionally absent from the v3-2 layout.
- Wall colliders / interior blockers / room-by-room wall occlusion - walls are visual only; outer containment is the merged boundary collider.
