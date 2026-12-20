# Blackout Below — Artist Handoff Brief (Tile Art)

**Date:** 16 Dec 2026  
**Project:** Blackout Below (2D top-down pixel art, Unity)  
**Tile size:** 32×32 pixels | **PPU:** 32  
**Reference rooms:** `Docs/References/Rooms/`  
**Example tiles (already sent):** `Docs/References/example tiles/` (tile1–tile6)

---

## 1. Art Style Reference

Use the images in `Docs/References/Rooms/` as the **sole style reference**. These references were already sent to the artist and are the approved target look — deliveries must stay close to them. Do not deviate from this look:

- **Perspective:** 2D top-down, orthographic
- **Mood:** Dark industrial sci-fi, dim lighting, moody atmosphere
- **Palette per room:** Muted greys, dark metals, accent lights (green monitors, red alerts, amber warnings)
- **Surface detail:** Rust, grime, pipe wear, caution stripes, floor grates

---

## 2. Rooms Needing Tiles (16 total)

| # | Room | Map Rect (x,y,w,h) | Type | Theme / Palette |
|---|------|-------------------|------|-----------------|
| 1 | Entrance | 2, 5, 14, 10 | Mandatory | Office / Control |
| 2 | Locker Room | 23, 2, 15, 7 | Optional | Locker / Storage |
| 3 | Crate Room | 47, 5, 15, 10 | Mandatory | Locker / Storage |
| 4 | S1 Intake & Cooling | 35, 17, 21, 14 | Mandatory | Lab / Medical |
| 5 | S2 Generator Hall | 2, 19, 20, 14 | Mandatory | Industrial / Generator |
| 6 | Infirmary | 23, 23, 11, 9 | Optional | Lab / Medical |
| 7 | Maintenance Office | 35, 34, 14, 10 | Optional | Office / Control |
| 8 | Utility Room | 2, 41, 17, 13 | Mandatory | Industrial / Generator |
| 9 | Hub Corridor | 20, 45, 66, 4 | Corridor | Corridor / Hub |
| 10 | S3 Control Wing | 21, 59, 32, 11 | Mandatory | Office / Control |
| 11 | Ventilation Hall | 21, 50, 27, 8 | Optional | Industrial / Generator |
| 12 | Workshop | 51, 34, 13, 10 | Optional | Industrial / Generator |
| 13 | Decon Chamber (ex-Dormitory) | 52, 74, 22, 9 | Optional | Locker / Decon |
| 14 | S4 Lab | 83, 57, 26, 14 | Mandatory | Lab / Medical |
| 15 | S5 Radio Room | 66, 17, 17, 16 | Mandatory | Office / Control |
| 16 | S6 Main Reactor | 87, 1, 25, 48 | Boss | Industrial / Generator |

---

## 3. Tile Palette Themes (5 themes)

Create one Tile Palette per theme. Each palette contains the **same categories**, different visuals:

| Category | Tiles needed per theme |
|----------|----------------------|
| **Floor** | Floor tile (base), floor variant, floor grate/drain |
| **Walls** | Wall tile (all 4 sides), wall corner, wall with pipe, wall vent |
| **Doors / Airlocks** | Door frame, door open, door closed, airlock inner/outer |
| **Props / Decals** | Lights, signs, crates, barrels, monitors, lockers, pipes overhead |

### Theme details

**Corridor / Hub** — Hub Corridor, branches  
Metal floor plates, yellow/black caution stripes, wall panels, overhead pipes, door frames.

**Office / Control** — Entrance, Radio Room, Control Wing, Maintenance Office  
Office floor, partition walls, desk edges, computer monitors, green CRT screens, paper notices.

**Lab / Medical** — S4 Lab, Infirmary, S1 Intake & Cooling  
Lab tiles, tiled walls, biohazard signs, medical cabinets, lab tables, beakers.

**Industrial / Generator** — S2 Generator Hall, Utility Room, Main Reactor, Ventilation, Workshop  
Heavy industrial floor, thick walls, large pipes, steam vents, machinery, control panels.

**Locker / Decon** — Locker Room, Crate Room, Decon Chamber  
Storage floor, metal walls, lockers, crates, barrels, decon shower stalls, hazard floor markings.

---

## 4. Deliverables for Each Room

Per room, provide:

1. **Sliced tiles** (32×32 each) — exported as individual PNGs or a sprite sheet with 32×32 grid
2. **Wall tiles** — must tile cleanly on all 4 sides (N, S, E, W) + corners
3. **Floor tiles** — seamless repeating pattern
4. **Prop sprites** — individual objects (lockers, crates, terminals, etc.) at 32×32 grid multiples
5. **Door / airlock frames** — match the 3-tile doorway width used in graybox

---

## 5. What NOT to Change

- **Map layout:** Do not change room coordinates, sizes, or connections in `Docs/MapOutline.md`
- **Tile size:** 32×32 fixed, PPU 32
- **Doorway width:** 3 tiles (standard), corridor width varies per room rect
- **Layer naming:** Floor = no collider, Walls = has collider

---

## 6. Folder Destination (Unity)

Place final tiles under:

```
Assets/_Project/Art/Tilemaps/Tiles/<RoomTheme>/
Assets/_Project/Art/Tilemaps/Palettes/<ThemeName>.palette
```

Example: `Assets/_Project/Art/Tilemaps/Tiles/Lab_Medical/`

---

## 7. Questions?

Ask the designer/producer before changing any room geometry or tile size. Style deviations should be approved first so the map stays consistent.
