# Stage 1 Gameplay Setup (v3-2 map, floor-only pass)

**Scope:** Entrance `(1,1,16,11)` → west bottom corridor (`y=3..5`) → Locker Room doorway (north-side stem, `x=29..31`, row `y=6`, single unlocked lower door) → 3-tile-long corridor-tiled entrance stem (`x=29..31`, `y=6..8`) → Locker Room `(21,9,20,7)` (`y=9..15`, Crowbar in a locker) → back to west bottom corridor → Crate Room `(54,1,17,11)` → S1 branch (`x=45..47`, `y=6..16`) → S1 Intake & Cooling `(39,17,24,16)`, Cooling System + Technician Log → L1 door at `x=38, y=22..24` → corridor → S2 Generator Hall `(1,17,24,16)`
**Reference:** `Docs/new propose map/Blackout_Below_Map_v3 (2).png` (v3-2, with floor-only pass)
**Builder:** `Assets/_Project/Editor/Stage1Builder.cs`
**Scene:** `Assets/_Project/Scenes/SampleScene.unity`
**Sound:** untouched — door/locker/machine scripts expose UnityEvents for the audio owner.

---

## How to build it in Unity

1. Wait for scripts to compile (check the Console for errors).
2. Run **`Blackout Below > Stage 1 > Rebuild Stage 1 (Graybox + Interactables)`**.
   - Rebuilds `MAP_GRAYBOX` / `MAP_LABELS` with the **floor-only v3-2 layout using the original room sizes**: Entrance `(1,1,16,11)`, Locker Room `(21,9,20,7)` (north of the west bottom corridor `(17,3,37,3)`), Crate Room `(54,1,17,11)`, S1 Intake & Cooling `(39,17,24,16)`, S2 Generator Hall `(1,17,24,16)`, Infirmary `(25,30,12,10)`, Utility Room `(1,42,20,15)`, Maintenance Office `(22,48,32,10)`, Hub Corridor `(21,42,77,3)`, S3 Control Wing `(23,64,38,12)`, Workshop `(63,55,13,11)`, S4 Lab `(95,61,30,15)`, S5 Radio Room `(72,14,20,18)`, and S6 Main Reactor `(100,21,55,30)` — 14 labeled areas, 6 gates, 45 markers, 6 crates, 6,144 floor cells. The old Ventilation Hall, Decon Chamber, and extra L3 gates are gone.
   - **Floor only:** no `Walls` tilemap, no wall art, no `WALL_DECOR`, and no per-cell invisible blockers. An invisible `MAP_GRAYBOX/BOUNDARY_COLLISION` root traces the outer edge of the floor union with **120 merged collinear `BoxCollider2D` runs** (60 horizontal + 60 vertical, ~0.2 thick, layer `Obstacle`). Corridors, door stubs, gates, markers, and crates are back to the pre-shrink positions — crate `(31,14)` is inside the Locker Room `y=9..15`.
   - Then builds the Stage 1 objects, the single lower passage door, and fog (with a null wall tilemap).
   - **Run a full Rebuild Stage 1 once** so `SampleScene.unity`, the preview, and the validation report match the floor-only layout and the old `Walls` / `WALL_DECOR` roots and `Art/Graybox/WallArt/` assets are removed.
   - To rebuild only the Stage 1 roots while keeping the existing graybox: **`Blackout Below > Stage 1 > Build Stage 1 Interactables`** (interactables, single lower door, and `STAGE1_VISIBILITY`; also removes the old L1 slab/standalone Crate Room crowbar and moves the editor-only L1 label). This does **not** apply graybox layout changes — use Rebuild Stage 1 for those.
3. Press **Play**.

---

## What gets created

| Object | Position (world) | Components | Purpose |
|---|---|---|---|
| `STAGE1_INTERACTABLES/Door_L1` | `(38.5, 23.5)` — gate cells `38, 22, 1, 3`, last corridor column flush against S1's left edge (`x=39`) | Trigger on `Interactable`, blocker on `Obstacle`, `Door`, `FogReveal` | Locked until Crowbar; first locked try plays Marco/Mayor dialogue |
| `STAGE1_INTERACTABLES/Door_LockerRoomPassage` | `(30.5, 6.5)` — single-leaf lower door across the south end of the Locker Room stem (`x=29..31`, row `y=6`) | Trigger `3.1 x 3` on `Interactable`, blocker `3 x 1.25` on `Obstacle`, `Door`, `FogReveal` | Unlocked toggle door; starts closed, opens/closes with E; blocks walking + fog LOS while closed |
| `STAGE1_INTERACTABLES/Locker_01 … Locker_10` | Locker Room south-side banks, x cells `23–27` and `34–38`, center y `10.0` (floor rows `y=9..10`, inside the room's `y=9..15` floor) | Trigger, `Locker`, `FogReveal`, `LowObstacle` blocker | Open lockers; `Locker_08` (x=36) hides the Crowbar |
| `STAGE1_INTERACTABLES/Machine_CoolingSystem` | `(51.0, 21.7)` — in S1 `(39,17,24,16)` (`y=17..32`), near the green machine diamond `(50.97, 21.71)` | Trigger, blocker on `Obstacle`, `Machine`, `StatusLight`, `FogReveal` | Press-to-repair placeholder; light turns green |
| `STAGE1_INTERACTABLES/Prop_Desk_CoolingLogs` | `(42.0, 19.0)` — in S1 near the `(42.20, 19.19)` `?` marker | `LowObstacle` blocker, sprite, `FogReveal` | Desk prop under the log |
| `STAGE1_INTERACTABLES/Note_TechnicianLog` | `(42.0, 19.05)` | Trigger, `Note`, `FogReveal` | Opens the readable technician log panel |
| `STAGE1_VISIBILITY` | Scene runtime | `FogOfWar` | Smooth line-of-sight fog (Option A) using the floor tilemap, a null wall tilemap, and the `Obstacle` layer |
| `MAP_GRAYBOX/BOUNDARY_COLLISION` | Outer edge of the floor union | 120 merged `BoxCollider2D` runs, layer `Obstacle` | Invisible outer containment + fog ray limit built by `MapGrayboxBuilder` |

Marco gets `PlayerInventory` and `PlayerInteractor` if they are missing.

### Locker Room 3-tile stem + single lower door

- **Layout:** the Entrance `(1, 1, 16, 11)` opens east onto the west bottom corridor `(17, 3, 37, 3)` (floor `y=3..5`), which also reaches the Crate Room `(54, 1, 17, 11)` and (via the north branch `(45, 6, 3, 11)`, rows y=6..16) S1 Intake & Cooling `(39, 17, 24, 16)`. The Locker Room `(21, 9, 20, 7)` sits **north** of that corridor at floor x=21..40, y=9..15. `DoorFloors[0] = (29, 6, 3, 3)` paints the full 3-tile-long stem `x=29..31, y=6..8`: row `y=6` is corridor-tiled doorway floor, and rows `y=7..8` are corridor-tiled entrance stem cells leading to the room floor at `y=9`. The other `DoorFloors` are the two 3-tile-long Maintenance stubs `(29, 45, 3, 3)` and `(47, 45, 3, 3)` (rows y=45..47) below the Maintenance Office `(22, 48, 32, 10)`.
- **No walls around the stem:** floor-only pass — no wall tiles or wall colliders flank the stem; the boundary collider runs only along the outer floor edge (for example the horizontal run along the corridor's north edge at y=6 on either side of the stem and the vertical runs at x=29 and x=32 for rows y=7..8).
- **Placeholder door art:** `door_locker_passage.png` (96x40 px, 3 x 1.25 world units, PPU 32) is a procedural **single-leaf** lower steel door: one hinged slab, one recessed mid panel, one centered armored slit window, one continuous deadbolt bar, one pull handle near the strike edge, one lock housing with amber status lens, a `LOCKER` stencil across the top beam, a hazard-striped kick band, left-edge hinges, and wear/rust streaks. There is no upper header/lintel sprite and no second leaf.
- **Behavior:** `Door.Configure(..., startLocked: false)` with `SetMotion(new Vector2(0f, 1.25f), 0.35f)`. It starts closed with its `Obstacle` blocker active (blocking movement and fog LOS). Interacting shows **Open door**; opening slides the visual up while fading it out and disables the blocker immediately. Interacting again shows **Close door**; closing restores the sprite/position and re-enables the blocker at the end of the motion. No key item is required, so the Locker Room and Crowbar stay reachable without the Crowbar (matching the L1 radio hint).

### Lockers

- 10 procedurally drawn steel lockers in two banks of 5 flanking the entrance stem (`x=23..27` and `x=34..38`), each standing fully inside the Locker Room (`y=9..15`) against its south edge, covering floor rows `y=9..10` with center `y=10.0`, so no locker overlaps the stem rows `y=6..8` or the stem columns `x=29..31`.
- Each locker has a body (`locker_body.png`), animated door (`locker_door.png`), trigger for interaction, and a `LowObstacle` blocker.
- Interact once -> door slides aside and fades (0.25 s), showing the interior.
- `Locker_08` (x=36) reveals the Crowbar inside; interact again -> **Take Crowbar**. Empty lockers show a short "Empty locker." toast and stop being interactable.
- The standalone `Pickup_Crowbar` in the Crate Room is removed.

### Floor-only graybox + invisible boundary

- **No walls or wall art:** `MapGrayboxBuilder` creates only the `Floor` tilemap under `MAP_GRAYBOX/Grid`. There is no `Walls` tilemap, no wall collider, no `WALL_DECOR`, and no generated wall-art assets. The earlier wall-art scripts are archived in `Docs/Archive/WallArt/` (outside `Assets`, not compiled), and `Stage1Builder` no longer re-enables a wall renderer or warns about missing wall decor.
- **Boundary collider:** `MAP_GRAYBOX/BOUNDARY_COLLISION` holds 120 merged collinear `BoxCollider2D` runs (60 horizontal + 60 vertical), ~0.2 units thick, layer `Obstacle`, placed immediately outside exposed floor edges. No per-cell invisible blockers; room/corridor junctions have no interior colliders.
- **Fog interaction:** `FogOfWar.Configure` receives the floor tilemap, `null` for the wall tilemap, and the `Obstacle` layer mask. Wall reveal is skipped. The 1,440-ray fan still tests closed door blockers, the L1 blocker, the cooling machine, and the outer boundary colliders, and the smooth floor reveal and `FogReveal` structure cutout behavior are unchanged. Because there are no wall colliders inside the map, rooms are no longer hidden from one another until entered; props and closed doors still cast soft shadows.

### L1 door + dialogue

- Positioned in the last corridor column `(38, 22..24)` — center `(38.5, 23.5)` — directly against S1's left edge (`x=39`) and spanning the corridor height (`y=22..24`), so the door sprite and `1 x 3` blocker seal the passage between the L1 corridor (`x=25..38, y=22..24`) and S1 `(39,17,24,16)`.
- Trying L1 without the Crowbar (first time) plays:
  1. **MARCO:** "The door is sealed and locked. I can't open it."
  2. **MAYOR — RADIO:** "Try the Locker Room. Find something in there you can use to open it."
- After that, locked attempts without the Crowbar show the toast, and once the Crowbar is in the inventory the prompt becomes **Force open with Crowbar**.
- Forces open permanently: blocker disabled (movement + vision), door slides up and fades.
- The radio-room callback later is intentionally not implemented yet (future Stage 5 content); `Door.onUnlocked` / `Door.onForcedOpen` and the inventory `"crowbar"` item are ready to drive it.

### Layout notes (original room sizes restored)

- The earlier width `-1` / height `-2` shrink was reverted: all 13 rooms are back to their pre-shrink v3-2 sizes, Hub Corridor stays `(21, 42, 77, 3)`, and the shrink-only corridor edits were reverted (`(71, 5, 31, 3)` and `(24, 58, 3, 6)`).
- S1 Intake & Cooling is `(39, 17, 24, 16)` (floor `y=17..32`), branch corridor `(45, 6, 3, 11)` (rows `y=6..16`). Stage 1 contents stay in place and remain on floor: `Machine_CoolingSystem` at `(51.0, 21.7)`, `Prop_Desk_CoolingLogs` at `(42.0, 19.0)`, `Note_TechnicianLog` at `(42.0, 19.05)`, markers `Machine_S1` at `(50.97, 21.71)` and `Item_S1` at `(42.20, 19.19)`.
- Locker Room is `(21, 9, 20, 7)` (floor `x=21..40, y=9..15`); lockers at center `y=10.0`, both item markers, and crate `(31, 14)` stay inside.
- Full validation: 6,144 / 6,144 floor cells reachable, 14 / 14 room centers reachable, 6 gates on floor, 45 markers on floor, 6 crates on floor, 0 errors, 0 warnings.

---

## Controls (Stage 1 playtest)

- **Move:** WASD / left stick (existing `PlayerMovement`)
- **Interact:** `E` / gamepad South
- **Advance dialogue:** `E` / gamepad South — **Close dialogue:** `Esc`
- **Close note:** `E` / `Esc` / gamepad South
- Movement pauses while a note or dialogue is open.
- Coordinate overlay debug keys: `F1` toggle, `F2` cycle mode, `F3` cycle origin; hover updates the tile readout, click selects a tile.

---

## Expected Stage 1 flow

1. Spawn at Entrance `(7, 9)`. The open floor is lit by line of sight from Marco; closed doors, props, and the outer boundary cast soft shadows, while rooms no longer have wall occluders between them.
2. Walk east out of the Entrance onto the west bottom corridor (`y=3..5`) to the **Locker Room doorway** (`x=29..31`, on the **north** side of the corridor at row `y=6`). At the doorway, interact with the **single lower `LOCKER` door** at `(30.5, 6.5)` (**Open door**): it slides up while fading, its `Obstacle` blocker disables, and the 3-tile-long corridor-tiled stem (`x=29..31, y=6..8`) opens north into the Locker Room (`y=9..15`). Open lockers (center y=10.0) until you find the **Crowbar** in `Locker_08` (right-hand bank center, x=36). Interact with the door again to close it (blocker and vision close).
3. Continue east along the bottom corridor to **Crate Room** (or take the north branch `x=45..47, y=6..16` directly up into **S1 Intake & Cooling** at `y=17..32`).
4. Inside S1, repair the **Cooling System** at `(51.0, 21.7)` (status light red -> green) and read the **Technician Log** on the desk at `(42.0, 19.0)`.
5. Try the **L1 door** at S1's west edge (`x=38, y=22..24`):
   - Without Crowbar -> Marco/Mayor dialogue once, then locked toast on later tries.
   - With Crowbar -> prompt `Force open with Crowbar` -> door slides open and the passage through the L1 corridor into **S2 Generator Hall** (corridor opens into S2's east edge at `x=24/25, y=22..24`) is clear.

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
| `FogOfWar` | `Assets/_Project/Scrips/World/` | Smooth line-of-sight fog overlay, floor reveal, structure reveal (null wall map supported) |
| `FogReveal` | `Assets/_Project/Scrips/World/` | Marks doors/machines/lockers/notes/desks to draw whole when visible |
| `MapCoordinateOverlay` | `Assets/_Project/Scrips/Common/` | Play-mode coordinate overlay: larger panel/fonts, hover-updating tile readout, click selection, F1/F2/F3 controls |
| `Stage1Builder` | `Assets/_Project/Editor/` | Builds Stage 1 interactables, passage door, fog setup; cleans legacy Stage 1 roots |
| `MapGrayboxBuilder` | `Assets/_Project/Editor/` | Builds the floor-only v3-2 rooms/corridors/gates/markers/labels + invisible boundary collider, preview, validation |

---

## Visibility notes (Option A + smooth fog)

- **Floor-only world:** there are no wall tiles or wall colliders. `MAP_GRAYBOX/Grid/Floor` is the only tilemap; `MAP_GRAYBOX/BOUNDARY_COLLISION` supplies the outer wall for movement and fog rays via 120 thin merged `BoxCollider2D` runs on `Obstacle`.
- **No per-tile fog.** `FogOfWar` builds a runtime mask texture (5 texels per world tile) covering the camera view + 2-tile padding and renders it as one billboard sprite (`FogOverlay`, sorting order 8, below Marco at 10 and above world props). Visibility comes from a 1,440-ray angular fan (`Physics2D.Linecast` against the `Obstacle` layer from Marco). Each texel is then tested in pure math against the ray clearance of its direction -> beyond the first blocker hit = fog, before it = lit. A separable 5-tap blur softens the edge, and bilinear filtering smooths it further.
- The vision origin sits low inside Marco's feet collider (`target.position + (0, 0.15)`), with a fallback to the root if an `Obstacle` ever overlaps it. Hugging the cooling machine or the boundary no longer puts the ray origin inside a blocker and blacks out the whole surroundings.
- Floor cells use the same clearance test (no extra physics queries). The mask is refreshed every ~0.1 s while Marco/camera moves, and every 0.25 s while idle (so opening doors updates the view). It is created at runtime, so the Scene view stays clean.
- **Wall reveal is skipped:** `wallTilemap` is `null` in floor-only scenes, so `FogOfWar` never searches for a `Walls` tilemap and runs no wall-seed/post-blur wall clearing. Rooms have no interior occluders, so the open floor reveals together except where a closed door, the L1 blocker, the cooling machine, or the outer boundary shadow falls. The old wall-reveal code remains guarded in `FogOfWar` for future use.
- **Structures stay whole (Option C):**
  - Doors, machines, lockers, desks, and notes carry `FogReveal`. If any sample point on the structure has clear line of sight — or the first blocker hit belongs to that structure itself — the whole sprite bounds are cut out of the fog mask after the blur so sprites are never sliced in half. If a door/prop blocks the structure completely, its whole sprite stays under the fog.
- `Obstacle` blocks vision (closed L1 door blocker, closed lower passage door blocker, machine blocker, outer boundary colliders). `LowObstacle` (crates, desk, lockers) blocks walking only and does not cast shadows.

---

## Intentionally not included yet

- Sound / noise spikes (owned by Eds); `Door.onForcedOpen`, `Door.onUnlocked`, `Locker.onOpened` / `onItemTaken`, and `Machine.onRepaired` are ready to hook.
- Repair mini-games (GDD 5.3) — Stage 1 uses a single-press placeholder.
- Maintenance note repair instructions — on hold per latest feedback (log text unchanged).
- Radio Room callback dialogue about the crowbar — future stage.
- NPC vision cones and bat AI — `FogOfWar` currently follows the player target only.
- Other gates L2–L4 (still graybox slabs, colliders disabled) and Stage 2+ interactables.
- Removed v3-2 rooms/corridors: Ventilation Hall, Decon Chamber, old `L3_Control_S3`, old `L3_Control_Radio`, and the old S1 ↔ Radio corridor — intentionally absent from the v3-2 layout.
- Wall tiles / wall art / room-by-room wall occlusion — removed by the floor-only pass (scripts archived in `Docs/Archive/WallArt/`).
