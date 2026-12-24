# BLACKOUT BELOW
## Game Design Document (Final)

**Working Title:** Blackout Below  
**Subtitle:** The Dark Is Listening  
**Fictional Virus:** Chiropteran-X  
**Version:** Final Draft  
**Status:** Approved for team reference  
**Sources:** Game Brief Draft 1, Lore & Story Draft v2, Plant Map v3

---

## TABLE OF CONTENTS
1. [Overview](#1-overview)
2. [Lore](#2-lore)
3. [Story](#3-story)
4. [Characters](#4-characters)
5. [Gameplay Systems](#5-gameplay-systems)
6. [Levels & Map](#6-levels--map)
7. [Controls](#7-controls)
8. [UI, HUD & Menus](#8-ui-hud--menus)
9. [Save, Tutorial & Enemy AI](#9-save-tutorial--enemy-ai)
10. [Art & Audio Direction](#10-art--audio-direction)
11. [Technical Notes (Unity)](#11-technical-notes-unity)
12. [Changes From the Original Brief](#12-changes-from-the-original-brief)
13. [Working Notes / TBD](#13-working-notes--tbd)

---

<a id="1-overview"></a>
## 1. OVERVIEW

| Item | Detail |
|------|--------|
| **Genre** | 2D top-down stealth / survival / horror-lite |
| **Platform** | **Android** (landscape, touch) for release; PC keyboard/gamepad for development & testing |
| **Camera** | Top-down, centered on the player, pans with movement |
| **Art style** | Pixelated 2D top-down |
| **Session length** | ~15 minutes (target, to be tuned during playtesting) |
| **Player character** | Marco, electrical engineer |
| **Core loop** | Explore → sneak past bats → repair machines → reveal lore → restore power |
| **Theme** | Sound is danger. Light is a resource. The truth is the reward. |

**Elevator pitch:**  
The underground city's power plant is failing, and the city's last engineer is sent to fix it. But the plant is infested with blind-ish, sound-hunting bats that caused the failures. Marco must repair the plant, uncover how the disaster began, and survive long enough to bring the lights back.

---

<a id="2-lore"></a>
## 2. LORE

### 2.1 Timeline (Reference Only)
Numbers are flexible and marked as placeholders; exact dates are not locked in-game dialogue.

| Time | Event |
|------|-------|
| ~30 years ago | Outbreak; underground research facility; mutation; escape |
| ~28 years ago | Chosen group moves underground; surface is nuked |
| ~20 years ago | Facility grows into a city; power plant at its heart |
| ~8 years ago | Plant becomes fully automated; skeleton crew only |
| ~4 years ago | Last deep inspection; sealed-section access restricted by the Mayor |
| ~2 years ago | Bats return through ventilation shafts; slow gnawing damage begins |
| ~6 months ago | Sector failures begin; reserve power activated |
| Game night | The Mayor calls Marco |

**Detailed lore beats:**

**1. The outbreak.**  
A pandemic caused by the fictional virus **Chiropteran-X** spreads across the surface. Bats are believed to be the source.

**2. The research facility.**  
The government builds an underground research facility to find a cure. One scientist, obsessed with why bats never got sick, experiments on them with gene editing. His acoustic experiments use high-frequency equipment to study how bats hear; his notes record that high frequencies disrupt them.

**3. The escape.**  
The mutated bats escape to the surface and spread out of control.

**4. The city.**  
Before the worst of it, a chosen group of people moves underground. The facility grows into a city with a power plant at its heart. The old research wing is sealed inside the plant: this becomes **the Lab**.

**5. The purge.**  
The surface is nuked to wipe out the bats and becomes radioactive. The bats survive by fleeing into deep caves, where they mutate further over generations. Their eyes weaken over time but do not disappear entirely. They now hunt mainly by sound.

**6. Decades of peace.**  
The city runs normally and everyone believes the bats died in the purge. The loud hum of the plant keeps the bats away because bats prefer quiet, dark places to roost. Nobody knows this.

**7. The return.**  
Small groups climb up from the deep caves through the ventilation shafts and roost in the quietest corners of the plant: vents, cooling tunnels, behind old panels. Their droppings (guano) and gnawing damage wires and machines. As the damage grows, the hum weakens, so more bats come. This is the **snowball effect**.

**8. The shortage.**  
The plant finally fails sector by sector. Power is unstable and parts of the city go dark, but it is not yet a complete blackout. The emergency reserve starts counting down.

---

### 2.2 Key Story Rule
Everyone in the city knows the history: a bat-borne outbreak forced them underground, and the surface was nuked to kill the bats. People believe the bats are extinct.

Nobody knows that:
- The bats survived the purge.
- The mutation began in this very plant.
- The bats are causing the power failures.

The surface is still radioactive. The city cannot go back up.

**Knowledge tiers:**

| Who | Knows |
|-----|-------|
| **Public** | General history. Believes the bats are extinct. |
| **The Mayor** | The power plant stands on the ruins of the old bat research facility. Suspects, but does not know for certain, that something survived. Restricted access to the sealed wing citing structural and contamination risks. |
| **Marco** | Maintenance knowledge only. Believes the plant is simply broken. |
| **Lab notes** | The full truth: experiments, mutation, high-frequency weakness, Specimen 01. |

---

### 2.3 The Bats

| Name | Description |
|------|-------------|
| **Swarm Bat** | Blind-ish mutated bats that survived the purge. Weak eyes; hunt mainly by sound. React to noise and emit a short-range echo "tick" the player can hear. The hum of a running machine weakens their echo. |
| **Carrier Bat** | A secondary strain from the cure experiments. Their bite carries a toxin. The research team developed an **antidote** and stored it in the Lab. |
| **Bat Queen** | The colony's matriarch: the largest and most evolved bat, humanoid, ~1.7 m tall, huge wingspan. She nests in the main reactor chamber and the colony follows her. |

---

### 2.4 The Bat Queen — Origin (Specimen 01)
The Bat Queen is **not** the scientist. The scientist was male and is long dead; the Queen is his creation.

- **Specimen 01** was the scientist's first survivor: a female bat, unusually large, with unusually sharp echolocation.
- Partial lab notes:
  - *"Specimen 01 shows accelerated growth and echo-learning beyond baseline."*
  - *"She remembers my voice."*
- She escaped with the mutated strain and survived the purge in the deep caves.
- Over the years she grew larger; her echo grew stronger. **The colony follows her echo like a beacon.**
- She nests in the reactor chamber: the warmest, most protected place in the plant, right beside her ancestral home in the sealed Lab.
- The weakening hum allowed her to settle there. The blaring radio signal finally wakes her.
- When backup kills her, the colony loses its beacon and scatters into the deep caves; the restored reactor hum pushes them back.

---

<a id="3-story"></a>
## 3. STORY

### 3.1 Prologue
Short intro: the **Mayor's radio briefing**. The Mayor calls Marco to report to the power plant. No long slides for now; gameplay starts quickly. (Prologue slides may be expanded later.)

### 3.2 Story Summary
The underground city is losing power and its emergency reserve is running low. Marco, the last engineer who knows the old plant, is sent in to restore it. Inside, everything is dark and strange noises come from the vents. The voice on his walkie-talkie guides him through his first repairs, but it never mentions bats, because the city believes they are extinct.

Marco reaches the **L1 door** and forces it open with a crowbar. The noise draws the first swarm. In his panic, Marco drops the walkie-talkie and breaks it. He is now alone and cannot call out.

As he repairs the cooling system, generator, fuse box, junction box, and control panel, he finds gnawed cables, guano, and technician logs. He reaches the **Radio Room**, but the radio is missing its frequency crystal. A note says it was moved to the **Lab**. Marco crosses the plant past roaming swarms and poison bats.

There, the scientist's notes reveal the truth: the bats survived, the mutation began in this very plant, and high frequencies disrupt them. Marco takes the frequency crystal and an antidote.

Back at the radio, Marco tunes it and calls the city for armed backup. The signal blares through the plant's speakers and wakes the **Bat Queen** in the reactor chamber. Marco uses the radio's transmitter module as a **Frequency Emitter**, buying time by stunning her, hiding, and throwing distractions until armed backup arrives and kills her. With the Queen dead, he restarts the main reactor. Its loud hum pushes the rest of the colony back into the deep caves. The city's lights return.

### 3.3 Five Parts
- **Protagonist:** Marco, an electrical engineer.
- **Goal:** Restore the power plant and return safely.
- **Conflict:** Darkness, broken machines, bats that hunt by sound, poison bats, and their leader, the Bat Queen.
- **Stakes:** If the reserve power runs out, the whole underground city dies.
- **Setting:** An old underground power plant, decades after the nuclear purge.

### 3.4 Three-Act Structure
| Act | Title | Beats |
|-----|-------|-------|
| **Act 1** | Setup | Marco enters, assumes a mechanical failure, and learns to sneak and repair (Entrance, S1). It ends with the L1 door and the first swarm. |
| **Act 2** | Confrontation | Difficulty rises as he repairs the generator and control wing, meets the poison bats, and uncovers the lore in the Lab (S2, S3, S4). |
| **Act 3** | Resolution | He repairs the radio, survives the Bat Queen until backup arrives, then restarts the main reactor and power returns (S5, S6). |

### 3.5 Reveal Pacing
1. Marco enters the plant. The player believes it is a mechanical failure.
2. Gnawed cables, guano, rustling in the vents. Some animal may be here.
3. The first swarm at the L1 door. Something alive is here, and it listens.
4. The Ventilation Hall, logs, and the missing radio crystal. The bats are a colony, and something in the Lab matters.
5. The Lab notes. The bats survived the purge, they are mutated, and the disaster started in this plant.
6. The Bat Queen in the reactor. The colony has a leader.

### 3.6 Ending
When the backup kills the Queen and Marco restarts the main reactor, its loud hum rises through the plant and pushes the remaining colony back into the deep caves. **"Power restored."** The city's lights return sector by sector.

**Sequel hook:** Parked for future discussion.

---

<a id="4-characters"></a>
## 4. CHARACTERS

| Character | Role | Notes |
|-----------|------|-------|
| **Marco** | Protagonist | Electrical engineer. Last engineer who knows the old plant. Carries flashlight, toolbag, and walkie-talkie (which breaks early). Has an in-game map but does not know the full layout—only maintenance knowledge. |
| **The Mayor** | Radio voice / authority figure | Pragmatist with guilt. Calls Marco at the start; receives his call at the end. Restricted deep-plant access to avoid panic and because the plant cannot be shut down. Sends armed backup after Marco proves the bats survived. Not a villain, but complicit in the silence. |
| **Swarm Bat** | Common enemy | Blind-ish; hunts by sound; patrols and swarms. |
| **Carrier Bat** | Special enemy | Bite carries toxin; antidote required. Secondary strain from cure experiments. |
| **Bat Queen** | Final boss | Specimen 01. Colony matriarch. Cannot be killed by Marco; backup kills her. |

---

<a id="5-gameplay-systems"></a>
## 5. GAMEPLAY SYSTEMS

### 5.1 Sound & Stealth (Core Mechanic)
Sound is the central mechanic. Every action Marco takes produces noise, and bats react to where the sound came from.

**Noise meter** (example values, to be tuned during playtesting):
- Sneak = 1 (low)
- Walk = 3
- Run = 7 (high)
- Bumping into object = 4
- Repair fail = 5
- Thrown distraction = 6 (noise source at impact point)

**Passive hearing:** Bats detect noise from far away if the noise level exceeds their hearing threshold.

**Echo "tick":** Bats emit a short-range ping. If Marco is within ~2 tiles with nothing blocking the echo, he is detected even when silent. The player can hear this tick as an audio cue.

**Hum masking:** Repaired zones emit a hum that masks Marco's noise and weakens the bats' echo. Unrepaired zones are silent, so every sound stands out.

**Fairness:** All noise comes from the player's own actions, so the game stays fair.

---

### 5.2 Power Chain
Machines depend on each other and must be repaired in order:

**Cooling System → Backup Generator → Junction Box → Control Panel → Main Reactor**

The radio is a side repair that runs on backup generator power and becomes available after the Control Panel, before the Main Reactor.

---

### 5.3 Repairs & Mini-Games
Three touch-friendly / keyboard-friendly mini-games:
1. **Wire matching:** Drag wires to matching colors.
2. **Switch sequence:** Tap switches in order.
3. **Valve timing:** Hold and release at the right moment.

Repairs need tools (pliers, screwdriver, wrench, wiring tools) and sometimes batteries and parts.
- Successful repair = zone hum activated (noise masking on).
- Failed repair = noise spike + bat attraction.

---

### 5.4 Light & Battery
- **Flashlight:** Cone-shaped light in front of Marco.
- **Night vision:** Wide radius around Marco; drains battery much faster than flashlight. Found **later in the map**, not a starter item.
- **Frequency Emitter:** Also consumes battery.
- Batteries are scattered across the map. **~17 packs (placeholder, not final)**.
- One battery resource powers multiple items, so the player must choose between light and progress.

---

### 5.5 Bat Encounters
- Fighting is possible but unwise. The crowbar can stun a bat, but every swing is loud and pulls other swarms toward Marco.
- **Distractions:** Throw objects to create noise elsewhere and lure bats away from Marco's position.
- **Hiding:** Lockers, desks, vents. Bats cannot see a hidden player.
- There are **no anti-bat weapons** because Marco never expected to meet bats.

---

### 5.6 Poison (Carrier Bat)
- Carrier Bat bite applies **Poison**: damage over time, blurred vision, louder breathing.
- **Antidote** (from the Lab) cures it.
- Proposed duration: 60–90 seconds, minimum health 10. *(TBD)*

---

### 5.7 Reserve Power (Time Limit)
- Countdown starts when gameplay begins.
- Starts at approximately **12–14 minutes**, extended by **+2 to +3 minutes** per repaired zone. *(Numbers TBD; final decision after playtesting.)*
- At zero: complete blackout → **Game Over**.

---

### 5.8 Checkpoints
| Checkpoint | Location |
|------------|----------|
| **CP1** | Generator Hall, after the generator |
| **CP2** | Control Wing, safe room |
| **CP3** | Lab, after getting the note |
| **CP4** | Main Reactor entrance (boss fight checkpoint) |

---

### 5.9 Final Boss: The Bat Queen
- **Goal:** Survive until armed backup arrives. Marco cannot kill her.
- **Tools:** Frequency Emitter pulses, cover, hiding, throwing distractions.
- **Behavior:** Bites for heavy damage; may call nearby swarms.
- **Resolution:** Backup kills the Queen. If Marco dies, he restarts at CP4.

---

<a id="6-levels--map"></a>
## 6. LEVELS & MAP

### 6.1 Stage Flow
```
PROLOGUE   Mayor radio briefing
S1         Entrance → Locker Room → [Crate Room: crowbar] → Intake & Cooling (repair, logs, clues)
L1 DOOR    Force open (crowbar) → NOISE SPIKE → first swarm → WALKIE-TALKIE BREAKS
S2         Generator Hall (repair → CP1) → Infirmary (bandage) → L2
UTILITY    Fuse box + spare batteries + supplies
HUB        Long corridor, roaming swarms
S3         Control Wing: junction box + control panel (CP2)
L3 OPENS   Poison Corridor (short, carrier bats) OR Service Duct (long, quiet)
S4         LAB (CP3) → lore reveal, frequency note, antidote [MANDATORY]
SHORTCUT   One-way back to the hub
S5         Radio Room → tune radio, call backup → QUEEN WAKES → take Frequency Emitter
L4 OPENS
S6         Main Reactor (CP4) → boss fight → backup kills Queen → repair reactor → ending
```

### 6.2 Locks
| Lock | Opened by |
|------|-----------|
| **L1** | Crowbar |
| **L2** | Generator |
| **L3** | Control panel |
| **L4** | Radio / backup called |

### 6.3 Rooms
| Room | Type | Content |
|------|------|---------|
| **Entrance** | Mandatory | Start point |
| **Locker Room** | Optional | Items |
| **Crate Room** | Mandatory-ish | Crowbar |
| **S1 Intake & Cooling** | Mandatory | Cooling system repair, technician logs, clues (guano, gnawed cables) |
| **S2 Generator Hall** | Mandatory | Generator repair, CP1, swarms |
| **Infirmary** | Optional | Bandage |
| **Utility Room** | Mandatory | Fuse box, spare batteries, supplies |
| **Hub Corridor** | Mandatory | Long hallway, roaming swarm patrol |
| **S3 Control Wing** | Mandatory | Junction box, control panel, CP2 |
| **Ventilation Hall** | Optional | Heavy guano, nests, lore evidence |
| **Decon Chamber** | Optional | Pre-entry decon stop before the Lab, hazmat lockers, shower stalls, access logs |
| **Maintenance Office** | Optional | Supplies, logs |
| **Workshop** | Optional | Supplies, tools |
| **Poison Corridor** | Route A | Short path, carrier bats |
| **Service Duct** | Route B | Long, quiet, dark path |
| **S4 Lab** | **Mandatory** | Lore reveal, frequency note, antidote, CP3 |
| **S5 Radio Room** | Mandatory | Radio repair, backup call, Frequency Emitter |
| **S6 Main Reactor** | Mandatory | Bat Queen boss fight, CP4, reactor repair |

### 6.4 Exploration & Backtracking
- Backtracking is allowed once areas open up.
- Optional rooms reward exploration with supplies and extra lore.

---

<a id="7-controls"></a>
## 7. CONTROLS

### Android (Release Target — Landscape, Touch)
- **Left side:** Joystick for movement; joystick tilt controls speed (sneak/walk/run).
- **Bottom middle:** Toolbar.
- **Right side:** Action buttons — toggle flashlight, interact, fix.
- Touch buttons should be large and stay clear of the screen edges.

### PC (Development & Testing Only)
- **WASD / Gamepad left stick:** Movement.
- **Keyboard / Mouse:** Interactions and mini-games.

---

<a id="8-ui-hud--menus"></a>
## 8. UI, HUD & MENUS

### HUD Layout
- **Left:** Joystick
- **Bottom middle:** Toolbar
- **Right:** Action buttons (toggle flashlight, interact, fix)

### Proposed HUD Indicators
- Health
- Noise meter
- Battery
- Poison indicator
- Reserve timer
- Map

*(Indicator list may be adjusted during implementation.)*

### Menus
- **Main menu:** Included.
- **Pause menu:** Included.

---

<a id="9-save-tutorial--enemy-ai"></a>
## 9. SAVE, TUTORIAL & ENEMY AI

### Save System
- **Checkpoint-only.** No manual save.

### Tutorial
- Help/instruction screen displayed before the player presses start.
- First repair includes simple on-screen instruction.
- Walkie-talkie guidance delivered via subtitle prompts.

### Enemy AI Behavior
- Bats patrol set routes and chase when aggroed.
- Aggro decays **a few seconds** after the noise meter drops or after Marco hides. Exact duration TBD.

---

<a id="10-art--audio-direction"></a>
## 10. ART & AUDIO DIRECTION

### Art
- **Style:** Pixelated 2D top-down.
- **Setting:** Dark industrial underground power plant.
- **Readability:** Clear silhouettes; light and darkness are gameplay elements.
- **Environment:** Dark industrial underground power plant. The current graybox uses the compact mini version of the v3-2 rooms (approved smaller room sizes, same topology) plus the 3-tile-tall Hub Corridor and corridor-tiled floors by room type (1,886 floor cells, 86x48 bounds), with visual wall art on all rooms and corridors: 3-tile-tall themed north bands for the 13 rooms, the Hub Corridor, and horizontal corridors, plus thin 1-tile side walls along vertical corridors (cells over floor skipped, overlap cells skipped; 851 visual wall cells; no wall colliders), and an invisible merged outer boundary collider (122 thin `Obstacle` runs).

### Audio (Most Important Part of the Experience)
**Key sounds:**
- Machine hum
- Rustling in the vents
- Echo "tick"
- Marco's breathing
- Radio static
- Wings of a swarm

Players are encouraged to use headphones. Final SFX list and music direction TBD.

---

<a id="11-technical-notes-unity"></a>
## 11. TECHNICAL NOTES (UNITY)

| Item | Detail |
|------|--------|
| **Engine** | Unity 2D (Universal Render Pipeline) |
| **Input** | New Input System (`Assets/_Project/PlayerControls.inputactions`) |
| **Movement script** | `Assets/_Project/Scrips/Player/PlayerMovement.cs` |
| **Main scene** | `Assets/_Project/Scenes/SampleScene.unity` |
| **Scripts folder** | `Assets/_Project/Scrips/` |

**Planned systems:**
- NoiseManager
- Bat AI (hearing, echo tick, patrol/chase)
- Flashlight / Night vision
- Battery system
- Repair mini-games
- Poison status & antidote
- Reserve power countdown
- Checkpoints
- Final boss fight

---

<a id="12-changes-from-the-original-brief"></a>
## 12. CHANGES FROM THE ORIGINAL BRIEF

- The Bat Queen is **killed by backup**, not driven away.
- **Drugs system removed**; the Lab gives only an **antidote**.
- **Carrier Bat** is a new enemy with a poison status.
- The **walkie-talkie** is a starting item that guides the player and **breaks at the L1 door**.
- The **crowbar** and a loud forced door are new.
- The **Lab is now a mandatory stop**, because the radio needs the frequency crystal from it.
- The **Frequency Emitter** comes from the radio's transmitter module.
- The Queen sleeps in the **main reactor chamber**, not in a soundproofed reactor wing.
- The game has **6 stages + interactive prologue** (was 5 levels).
- Platform is **Android**, with PC controls for testing only.

---

<a id="13-working-notes--tbd"></a>
## 13. WORKING NOTES / TBD

| # | Item | Status |
|---|------|--------|
| 1 | Health values (max HP, bandage heal amount) | On hold |
| 2 | Throwable inventory (slots/count) | On hold |
| 3 | Poison damage and duration values | On hold |
| 4 | Battery count & drain rates | ~17 packs placeholder |
| 5 | Reserve countdown numbers | Target ~15 minutes; finalized during playtesting |
| 6 | Boss values (stun length, pulses per charge) | On hold |
| 7 | Audio / SFX final list | On hold |
| 8 | Menu settings (volume, controls, language) | On hold |
| 9 | Accessibility options (subtitles, colorblind, screen shake) | On hold |
| 10 | Difficulty options | On hold |
| 11 | Localization | On hold |
| 12 | Sequel hook | Parked |

---

*End of GDD. This document is the single source of truth for the Blackout Below project. Update only after team consensus.*