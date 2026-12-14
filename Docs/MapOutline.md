# Blackout Below — Map Outline v2

**Status:** Built into `Assets/_Project/Scenes/SampleScene.unity` on 14 Dec 2026.
**Reference:** `Docs/Memory/images/Blackout_Below_Map_v3.png`
**Preview:** `Docs/MapOutline_Preview.html` (or `Docs/MapOutline_Preview.svg`)
**Validation:** `Docs/MapOutline_Validation.txt`
**Builder:** `Assets/_Project/Editor/MapGrayboxBuilder.cs`
**Menu:** `Blackout Below > Map > Build Graybox Outline`

---

## How to apply it to SampleScene

In the open Unity editor, wait for scripts to compile, then use
**Blackout Below > Map > Build Graybox Outline**.

Or close Unity and run:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Noel Ocampo\Blackout below" `
  -executeMethod MapGrayboxBuilder.BuildBatch `
  -logFile "Logs\map-build.log"
```

Batch mode requires a valid editor license. If the license is unavailable, the menu command works inside the licensed editor.

The builder is idempotent. It deletes and rebuilds only `MAP_GRAYBOX` and `MAP_LABELS`. It does not touch Marco, the camera, UI, or recovery assets. The flag trigger `Temp/auto-build-graybox.flag` is available for agent-driven rebuilds; it is consumed only after a successful build.

---

## Tested result

| Check | Result |
|---|---|
| Floor cells | 5,189 |
| Wall cells | 1,393 |
| Rooms | 16 |
| Gates | 8 (4 lock tiers) |
| Floor reachability | 5,189 / 5,189 |
| Unreachable cells | 0 |
| Room reachability | 16 / 16 |
| Validation errors | 0 |
| Validation warnings | 0 |
| Player spawn | `(7, 9)` — Entrance floor |

The wall tilemap produces a populated `CompositeCollider2D` with `Geometry Type = Polygons` and `Generation Type = Synchronous`.

---

## Scale and movement

| Item | Value |
|---|---|
| Tile size | 32×32 |
| PPU | 32 |
| Marco placeholder | 32×64 (1×2 world units) |
| Marco root | At the feet / bottom-center |
| Marco collider | 0.70 × 0.25, offset Y 0.125 |
| Camera | Orthographic 5.625 (~20×11.25 tiles) |
| Camera follow | Centered, no smoothing: Marco's body midpoint (+1 Y) stays in the screen center |
| Doorways | 3 tiles |
| Branch corridors | 3 tiles |
| Hub corridor | 4 tiles |
| Wall thickness | 1 tile |

Marco spawns at **Entrance (7, 9)**. The camera starts at `(7, 10)` and follows the same offset.

---

## Rooms

Coordinates are tile cells: `(x, y, width, height)` with the origin at the bottom-left.

| Room | Rect | Size | Type | Connections |
|---|---|---:|---|---|
| Entrance | `2, 5, 14, 10` | 14×10 | Mandatory | Locker Room / Crate corridor |
| Locker Room | `23, 2, 15, 7` | 15×7 | Optional | Entrance corridor, Crate Room |
| Crate Room | `47, 5, 15, 10` | 15×10 | Mandatory | Locker Room, S1, **L4** to Reactor |
| S1 Intake & Cooling | `35, 17, 21, 14` | 21×14 | Mandatory | Crate Room, **L1** to S2, **L3** to Radio |
| S2 Generator Hall | `2, 19, 20, 14` | 20×14 | Mandatory | **L1**, **L2** to Utility, Infirmary corridor |
| Infirmary | `23, 23, 11, 9` | 11×9 | Optional | S2 ↔ S1 corridor |
| Maintenance Office | `35, 34, 14, 10` | 14×10 | Optional | Hub |
| Utility Room | `2, 41, 17, 13` | 17×13 | Mandatory | S2 via **L2**, Hub |
| Hub Corridor | `20, 45, 66, 4` | 66×4 | Corridor | Utility, Maintenance, Workshop, S3, Radio, **L4** to Reactor |
| S3 Control Wing | `21, 59, 32, 11` | 32×11 | Mandatory | Hub via **L3**, Ventilation, top corridor |
| Ventilation Hall | `21, 50, 27, 8` | 27×8 | Optional | S3 |
| Workshop | `51, 34, 13, 10` | 13×10 | Optional | Hub |
| Dormitory | `52, 74, 22, 9` | 22×9 | Optional | S3 top corridor, Lab |
| S4 Lab | `83, 57, 26, 14` | 26×14 | Mandatory | Poison Corridor (S3), Service Duct, Dormitory |
| S5 Radio Room | `66, 17, 17, 16` | 17×16 | Mandatory | Hub, S1 via **L3** |
| S6 Main Reactor | `87, 1, 25, 48` | 25×48 | Boss | Hub via **L4**, Crate via **L4** |

---

## Route

```text
Entrance
  → Locker Room
  → Crate Room
  → S1 Intake & Cooling
  → L1 (crowbar)
  → S2 Generator Hall
  → L2 (generator)
  → Utility Room
  → Hub Corridor
  → S3 Control Wing
  → L3 (control panel)
  → Poison Corridor (short, carriers) OR Service Duct (quiet)
  → S4 Lab
  → Service Duct → L3 → Hub (return)
  → S5 Radio Room
  → L4 (radio / backup called)
  → S6 Main Reactor
```

Alternate links and branches:

- **Radio Room ↔ S1** through its own L3 gate. This is a second way to reach the radio.
- **S3 → top corridor → Dormitory → Lab**. The Dormitory is an optional above-ground bridge.
- **Hub → L4 → Reactor** (east door) and **Crate → L4 → Reactor** (south door). The radio unlocks both.
- **Infirmary** is a side room off the S2 ↔ S1 corridor.
- **Ventilation Hall** hangs south of S3 and is reached from S3.
- **Maintenance Office** and **Workshop** open directly south off the Hub.
- **Utility Room** connects to the Hub from the west end.

---

## Gates

| Gate | Cells | Tier |
|---|---|---:|
| `L1_Crowbar` | `28, 19, 2, 3` | L1 crowbar |
| `L2_Generator` | `9, 36, 3, 1` | L2 generator |
| `L3_Control_S3` | `31, 72, 3, 1` | L3 control panel |
| `L3_Control_Poison` | `55, 62, 2, 3` | L3 control panel |
| `L3_Control_Radio` | `60, 22, 2, 3` | L3 control panel |
| `L3_Control_Service` | `75, 50, 3, 1` | L3 control panel |
| `L4_Radio_Hub` | `86, 45, 1, 4` | L4 radio |
| `L4_Radio_Crate` | `80, 10, 1, 3` | L4 radio |

All four L3 gates share the control-panel unlock. Both L4 gates share the radio unlock.

**Graybox pass:** gate slabs are visual only; their `BoxCollider2D` is disabled so the whole map can be inspected on foot. Locked collision comes back with the gameplay pass.

---

## Generated scene objects

```text
MAP_GRAYBOX
├── Grid
│   ├── Floor                 (Tilemap, no collider)
│   └── Walls                 (Tilemap + TilemapCollider2D + CompositeCollider2D + static Rigidbody2D)
├── LOCKED_DOORS
│   ├── L1_Crowbar            (orange)
│   ├── L2_Generator          (yellow)
│   ├── L3_Control_S3         (blue)
│   ├── L3_Control_Poison     (blue)
│   ├── L3_Control_Radio      (blue)
│   ├── L3_Control_Service    (blue)
│   ├── L4_Radio_Hub          (magenta)
│   └── L4_Radio_Crate        (magenta)
├── LOW_OBSTACLES
│   └── Crate_01 … Crate_06   (1×1, LowObstacle layer)
└── MARKERS
    ├── PlayerSpawn
    ├── BatSpawn_01 … 03
    ├── Patrol_S2_A/B, Patrol_Hub_A/B, Patrol_Lab_A, Patrol_Reactor_A
    ├── NoiseNode_S2_01, NoiseNode_Hub_01/02
    └── Checkpoint_CP1 … CP4   (trigger colliders, Interactable layer)

MAP_LABELS
└── EditorOnlyVisual          (hides all labels in Play mode)
    ├── 16 room labels
    ├── 8 gate labels
    └── START label
```

Marco, the camera, and the global light are outside the generated roots, so rebuilding the map does not duplicate them.

---

## Collision

- **Walls** — `TilemapCollider2D` merged into `CompositeCollider2D`, static `Rigidbody2D`, layer `Obstacle`.
- **Locked doors** — visual slabs with `BoxCollider2D` disabled for this walkthrough pass, layer `Obstacle`.
- **Crates** — solid `BoxCollider2D`, layer `LowObstacle`.
- **Checkpoints** — trigger `CircleCollider2D`, layer `Interactable`.
- **Marco** — feet-only collider, layer `Player`, zero-friction material.
- **Floor** — no collider.

Layers created: `Player`, `Bat`, `Obstacle`, `LowObstacle`, `Interactable`, `Pickup`, `HidingSpot`.
The `Player` tag is also created.

---

## Markers

- `PlayerSpawn` — `(7, 9)`
- `BatSpawn_01` (S2), `BatSpawn_02` (Ventilation), `BatSpawn_03` (Reactor)
- `Patrol_S2_A/B`, `Patrol_Hub_A/B`, `Patrol_Lab_A`, `Patrol_Reactor_A`
- `NoiseNode_S2_01`, `NoiseNode_Hub_01/02`
- `Checkpoint_CP1` to `Checkpoint_CP4`

---

## Review items

1. **Hub is one long straight corridor (66 tiles).** It matches the reference, but it may need bends or alcoves later to break line of sight.
2. **Poison Corridor and Service Duct have different roles but similar travel time.** Poison is the direct S3 → Lab link; Service Duct is the longer loop with the Hub connection.
3. **Gates are currently passable.** Decide whether to keep them visual-only for graybox review or restore collision with a debug unlock toggle.
4. **Radio Room is a hub-side destination, not a Reactor door.** The L4 unlock is represented by two gates: Hub → Reactor and Crate → Reactor.
5. **Lab has three approaches:** Poison Corridor, Service Duct, and Dormitory via the top corridor.
6. **No props, machines, pickups, or final art.** This pass is geometry, collision, markers, and scale only.

---

## Build notes

1. The builder deletes and rebuilds `MAP_GRAYBOX` and `MAP_LABELS`.
2. Manual edits inside those roots are replaced on rebuild.
3. Generated art lives in `Assets/_Project/Art/Graybox/` and `Assets/_Project/Art/Placeholders/`.
4. The preview and validation files are written to `Docs/`.
5. Rebuilding twice produces the same counts: no duplicate roots, doors, crates, markers, or labels.
6. `SampleScene` is saved automatically after a successful build.
