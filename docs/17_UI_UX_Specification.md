# UI / UX SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes gap **B7** (UI flows) in `00_Index_and_Decision_Log.md`
> §4. `01` §11 only defined art direction (isometric camera, clean UI); this document
> defines the screens, flows and feedback rules that `08` Phase 5 and `10` Phase 5
> acceptance ("inventory working", "skills cast") verify.

---

## TABLE OF CONTENTS

1. [Design Principles](#1-design-principles)
2. [Screen Inventory](#2-screen-inventory)
3. [HUD](#3-hud)
4. [Inventory Flow](#4-inventory-flow)
5. [Passive Tree Flow](#5-passive-tree-flow)
6. [Skill & Socket Flow](#6-skill--socket-flow)
7. [Tooltip Rules](#7-tooltip-rules)
8. [Input & Keybinds](#8-input--keybinds)
9. [Feedback & Game Feel](#9-feedback--game-feel)
10. [Accessibility & Readability](#10-accessibility--readability)
11. [Test Cases](#11-test-cases)

---

## 1. DESIGN PRINCIPLES

| # | Principle | Meaning |
|---|-----------|---------|
| P1 | **One-hand combat readability** | all combat-critical information visible without opening panels (HP, resource, cooldowns, telegraphs) |
| P2 | **Never block the game** | panels are overlays; the world keeps rendering; combat pauses only in single-player menus (explicit decision: **inventory/tree do NOT pause** — ARPG convention; ESC menus do) |
| P3 | **Data-driven** | every item/skill/passive tooltip is generated from the same JSON the combat core reads — no hand-written UI copy that can drift from stats |
| P4 | **Minimalist, per `01` §11.1** | no decorative chrome; flat panels, high contrast text, readable at 1080p |
| P5 | **Controller-ready later** | layout uses focusable containers from day one (nav via `08` Phase 5), but keyboard/mouse is the slice's verified input |

---

## 2. SCREEN INVENTORY

| # | Screen | Opened by | Status in slice |
|---|--------|-----------|-----------------|
| 1 | Main menu | boot | ✅ minimal (New/Load/Quit) |
| 2 | HUD | always | ✅ §3 |
| 3 | Inventory | `I` | ✅ §4 |
| 4 | Passive tree | `P` | ✅ §5 |
| 5 | Skills / sockets | `K` | ✅ §6 |
| 6 | Character sheet | `C` | ✅ (read-only stats) |
| 7 | Map | `M` | ✅ minimal (current area + exits) |
| 8 | Achievement panel | `U` | ✅ list + progress (`16` §7) |
| 9 | Settings (video/audio/keys) | ESC | ✅ basic |
| 10 | Death screen | on death | ✅ respawn prompt |
| 11 | Trade / stash / crafting bench | — | ❌ out of slice (`14` §8) |

All screens are **Godot scenes** in `src/Godot/UI/`; they call the pure core through
adapters only (`02` golden rule: no gameplay logic in UI code).

---

## 3. HUD

### 3.1 Layout (1080p reference)

```
[Area name + minimap]                                [Achievement toast]
                    (world view — center)
[HP bar]  [Resource bar]              [Skill bar: 1-6 + LMB/RMB]
[Buff icons row]                       [DoT incoming indicators]
```

### 3.2 Elements

| Element | Content | Refresh |
|---------|---------|---------|
| Health bar | `Health / MaxHealth` (+ ES overlay segment if ES > 0) | every frame (cheap read) |
| Resource bar | Energy or Mana depending on active resource type (`D-P08`) | every frame |
| Skill bar | 8 slots: icon, cooldown radial overlay, charge count | on change + frame |
| Buff/debuff tray | icon + remaining duration (`11` §6) | 10 Hz |
| Damage numbers | floating, crits larger + different color | on `HitResult` |
| Enemy health bars | above elite/boss only (trash shows on hit, fades 3 s) | on damage |
| Boss frame | name, phase pips, HP% (`15` §7.2) | on phase change |
| Hit indicator | directional red vignette on damage taken | on `OnDamageTaken` |
| "Immune" text | on hitting an immune boss (`15` §7.4) | on `HitResult.Immune` |

### 3.3 Rules

- HUD never allocates per frame (pooled labels — matches `02` §6.2).
- Damage numbers capped at **30 concurrent** (oldest recycled) — perf + readability.
- All numbers use the combat core's formatting helper (one source of truth for rounding).

---

## 4. INVENTORY FLOW

### 4.1 Model

| Rule | Value |
|------|-------|
| Grid | **12 × 8 = 96 cells** |
| Item footprints | weapons 1×3 (2H 1×4), helm/chest 2×2/2×3, gloves/boots 1×2, jewelry 1×1 (simplified slice sizes) |
| Stacking | stackables (none in slice — no currency) |
| Overflow | drops that don't fit go to a **stash overflow list** shown as "N items waiting" — never silently deleted |

### 4.2 Interactions

```
Click item        → pick up (attaches to cursor)
Click slot       → place / swap (swap returns old item to cursor)
Shift+click      → quick-equip to matching slot (validates `14` §5.3 rules)
Ctrl+click       → move to/from overflow
Right-click      → open item context: Equip / Compare / Drop (Drop confirm)
Hover           → tooltip (§7)
```

### 4.3 Equip validation feedback

On failed equip (`14` §5.3): the reason is shown **inline** under the cursor
("Requires 42 Intelligence", "Two-handed weapon occupies off-hand") — not as a modal.

### 4.4 Compare tooltip

Hovering an equippable item while a relevant slot is filled shows a **diff column**:
green/red deltas for every stat that changes after recompute (uses the core's derived
stat diff — UI never recomputes stats itself).

---

## 5. PASSIVE TREE FLOW

| Rule | Value |
|------|-------|
| Open | `P`; tree is a pannable/zoomable canvas (min 40 %, max 150 % zoom) |
| Available points | badge on the panel button: `PassivePointsAvailable` (`12` §4.1) |
| Hover node | highlight + tooltip: name, stats, node type (Standard/Linked/Alternative/Keystone) |
| Click empty node | if allocatable → spend point, animate path; else → reason tooltip ("Requires an adjacent allocated node") |
| Alternative node taken | its pair **greys out with lock icon** and tooltip explains which node blocked it (`12` §4.2) |
| Respec mode | toggle button "Respec" → clicking a taken node refunds it (cascade per `12` §6); cursor turns red |
| Search box | filters by stat keyword (post-slice nicety; slice: skip) |

**Undo rule:** allocation is instant and authoritative (server = core), but a single
"Undo last" is offered until the panel closes (safe-guard against misclicks; not a full
respec log).

---

## 6. SKILL & SOCKET FLOW

### 6.1 Skills panel (`K`)

```
[Skill bar slots]        [Selected skill detail]
  1: Emberfall              Active: Emberfall
  supports: SUP001, SUP004   DPS: 412   Cost: 12 Energy
  cooldown: 0.0 s             supports: [open sockets]
```

### 6.2 Socketing rules

| Action | Result |
|--------|--------|
| Click a support gem in inventory | pick up |
| Click an open socket on the skill | insert — **validation runs first**: required tags compatibility (`07` §3.2), `requiredTags: ["All"]` wildcard special case (`D-T08`, fixes X12) |
| Incompatible | gem stays in cursor, tooltip states which tag failed |
| Click a filled socket | remove gem back to inventory |
| Skill bar assignment | drag skill icon to a bar slot, or press `1–8` while hovering |

### 6.3 Live preview

Inserting/removing a support immediately recomputes and displays the skill's tooltip DPS
and cost — the player sees the effect without casting (uses the same calculation path as
`07` §10, exposed via a pure-core query).

---

## 7. TOOLTIP RULES

1. **Single formatter:** all tooltips go through `TooltipBuilder` in the core (not UI) so
   displayed numbers are identical to simulated numbers (`19`).
2. **Format:**
   ```
   [Rarity-colored name]           ← generated name, D-I02
   [Base type]  ·  [ilvl]
   ────────────────
   [Implicit mods — always]
   [Prefix/suffix mods — colored by mode: Added white, Increased orange, More cyan]
   [Requirements: level / STR / DEX / INT]
   [Flavor text — italic, only for Uniques]
   ```
3. **Comparisons** only for equippable items into a filled slot (§4.4).
4. **Unknown/invalid data** (mod deleted by a mod, `13` §4.3): show "invalid modifier"
   in gray — never a blank line or exception.
5. Tooltips never show raw internal ids; dev-mode toggle may overlay ids for debugging.

---

## 8. INPUT & KEYBINDS

| Action | Default | Rebindable |
|--------|---------|------------|
| Move | LMB hold | ✅ |
| Skill 1–8 | `1`–`8` | ✅ |
| Primary/secondary skill | LMB / RMB (when bound) | ✅ |
| Potion-like (none in slice) | — | — |
| Inventory / Tree / Skills / Sheet / Map / Achievements | `I` `P` `K` `C` `M` `U` | ✅ |
| Hold ground / force move | `Space` | ✅ |
| Show items on ground | `Alt` | ✅ |
| Close panel / menu | `ESC` | — |
| Screenshot | `F12` | ✅ |

- Keybinds persist in settings (not in save file — machine-local, `13` §2.4).
- Input is **edge-triggered for casts** (one press = one cast attempt) — prevents
  accidental multi-cast from held keys.

---

## 9. FEEDBACK & GAME FEEL

| Event | Feedback |
|-------|----------|
| Hit landed | damage number + hit sound + tiny enemy flinch |
| Crit | larger number, distinct SFX, screen-shake micro (≤ 2 px) |
| Kill | kill sound, corpse persist3 s, XP bar tick |
| Level up | golden burst + toast + sound (`12` §2) |
| Achievement | top-right toast, 4 s, sound |
| DoT ticking on player | red vignette pulse at tick rate (`D-C10`) |
| Boss phase change | boss frame flash + transition anim visible (`15` §7.2) |
| Pickup | item label pop on `Alt` and auto-pop for Rare+ for 2 s |
| Error (full inventory, failed equip) | red floating text at cursor + error SFX |

**Rule:** every player action has *some* response within **100 ms** — a silent action is
a bug (this is what `10` Phase 5 "skills cast" really tests).

---

## 10. ACCESSIBILITY & READABILITY

| Concern | Slice decision |
|---------|----------------|
| Color independence | rarity and mod modes are **also** distinguished by text/prefix, not color alone |
| Font scaling | UI scale setting 80 %–120 % |
| Screen shake / flash | both toggleable + intensity slider |
| Minimap | toggleable; area name always readable in HUD |
| Localization | **out of slice** (`00` §4 deferred list); all user-facing strings go through a `Loc.Key()` wrapper from day one so localization is a later data drop |

---

## 11. TEST CASES

| # | Case | Expected |
|---|------|----------|
| U1 | Hover every item type | tooltip renders, no blank lines, numbers match core query |
| U2 | Shift+click equippable with low INT | rejected, reason shown, no state change |
| U3 | Shift+click valid item | equipped, diff correct, old item to cursor |
| U4 | Inventory full + new drop | overflow list grows, item never lost |
| U5 | Take both sides of an Alternative pair | second click blocked with lock explanation (`12` §4.2) |
| U6 | Respec a mid-path node | cascade refund, badge updates (`12` §6) |
| U7 | Insert incompatible support | blocked with failing-tag reason (wildcard `All` works, `D-T08`) |
| U8 | Insert/remove support | tooltip DPS updates identically to `07` §10 math |
| U9 | Hold skill key | exactly one cast per press |
| U10 | Cooldown active | radial overlay matches core cooldown to the tick |
| U11 | Boss immune hit | "Immune" text shown (`15` §7.4) |
| U12 | 30+ simultaneous damage numbers | cap enforced, no allocation spike |
| U13 | Achievement unlock | toast once; panel shows unlocked state after reload (`13`) |
| U14 | 80–120 % UI scale | no clipped text at 1080p |

---

*Document maintained by development team. Created: 2026-01-05. Closes gap B7 of
`00_Index_and_Decision_Log.md`.*
