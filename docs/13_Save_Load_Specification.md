# SAVE / LOAD SPECIFICATION
## Next-Generation ARPG Framework

> **Authority:** New spec — closes gap **B2** in `00_Index_and_Decision_Log.md` §4.
> `08` Phase 3 task 3.7 and Phase 6 task 6.4, `10` Phase 3/6 "Save/Load functional"
> are verified against this document.

---

## TABLE OF CONTENTS

1. [Design Goals](#1-design-goals)
2. [Save Contents](#2-save-contents)
3. [File Format](#3-file-format)
4. [Versioning & Migration](#4-versioning--migration)
5. [Write & Read Flow](#5-write--read-flow)
6. [Integrity & Failure Handling](#6-integrity--failure-handling)
7. [Slots & Autosave](#7-slots--autosave)
8. [Security Notes](#8-security-notes)
9. [Test Cases](#9-test-cases)

---

## 1. DESIGN GOALS

| Goal | Meaning |
|------|---------|
| **Deterministic** | Loading a save reproduces the exact combat state — RNG seed, game clock and entity states are persisted (`11` §8.4) |
| **Forward-migratable** | Old saves load after schema changes via explicit migrations (§4) |
| **Data-driven** | Save contains only *state*, never definitions — all content re-reads from validated JSON (`05`) |
| **Crash-safe** | A torn write never destroys the previous good save (§6) |
| **Mod-safe** | Saves record which mods were active; missing mod content is reported, not crashed on (§18) |

**Out of slice:** cloud saves, cross-device sync, anti-tamper beyond checksum.

---

## 2. SAVE CONTENTS

### 2.1 Character (persisted)

| Field | Type | Source spec |
|-------|------|-------------|
| `characterId` | GUID | `04` §2.4 |
| `name` | string | |
| `level`, `experienceTotal` | int, long | `12` §1 |
| `attributePoints` | { str, dex, int } earned & spent | `12` §3 |
| `passivePointsSpent`, `takenNodeIds` | int, string[] (`"PNS001"`) | `12` §4, D-T11 |
| `specializationPoints`, `activeSpecializations` | int, string[] | `12` §5, D-T11 |
| `health`, `mana`, `energy`, `energyShield` | float | `11` §7 |
| `skillGemLoadout` | per slot: `{ skillId, supportIds[] }` | `07` §2 |
| `equippedItems` | per slot: `itemId` | `05` §5 |
| `inventory` | `itemId[]` (item instances, §2.3) | |
| `mapProgress` | current area, completed areas, endgame tiers | `16` |
| `achievements` | `achievementId[]` | `16` §7 |
| `playTimeSeconds` | long | |

### 2.2 World / session (persisted)

| Field | Type | Notes |
|-------|------|-------|
| `rngSeed`, `rngState` | ulong, ulong | combat RNG — required for determinism |
| `gameClockSeconds` | double | accumulated game time (never wall clock) |
| `difficulty` | enum | normal (slice) |
| `activeEffects` | DoT/buff instances (see 2.4) | saved only at safe points |
| `spawnTablesState` | per-area respawn counters | deterministic loot/spawn rolls |

### 2.3 Item instances

Items are **instances**, not templates: `itemId` (instance GUID) → `{ baseTypeId, rarity,
prefixIds[], suffixIds[], implicitIds[], uniqueId?, rolledValues[] }`.
Affix *definitions* are never saved — only the rolled IDs and values (`14` §3).

### 2.4 What is NOT saved

- Derived stats (recomputed from gear + passives + attributes on load — `12` §7).
- Content definitions (skills, supports, monsters — reloaded from JSON and schema-validated).
- Transient combat state mid-fight: **saves are taken at safe points only** (§7).
- UI state (open panels, cursor).

---

## 3. FILE FORMAT

### 3.1 Container

```
save_XX.dat = [ 8-byte magic "ARPGSAVE" ]
              [ uint32 formatVersion ]
              [ uint32 payloadLength ]
              [ uint32 crc32 of payload ]
              [ payload: gzip( UTF-8 JSON ) ]
```

- **JSON payload** (human-readable, diffable, mod-friendly) compressed with gzip.
- Binary header is fixed 24 bytes — lets the loader reject garbage cheaply.
- Extension `.dat` avoids OS associations with editable `.json`.

### 3.2 Payload skeleton

```json
{
  "formatVersion": 1,
  "contentVersions": { "framework": "1.0.0", "content": "1.0.0" },
  "activeMods": ["example-mod@1.2.0"],
  "savedAtUtc": "2026-01-05T00:00:00Z",
  "character": { "...": "see §2.1" },
  "world":     { "...": "see §2.2" },
  "items":     { "<instanceId>": { "...": "see §2.3" } }
}
```

`contentVersions` mirrors the `schemaVersion`/`contentVersion` scheme of `05` §2.

---

## 4. VERSIONING & MIGRATION

### 4.1 Two independent versions

| Version | Meaning | Change policy |
|---------|---------|---------------|
| `formatVersion` | structure of this spec | bump on any layout change; **requires a migration function** |
| `contentVersions` | game content schema | validated by `05` rules; mismatch handled by content loader, not by save loader |

### 4.2 Migration pipeline

```
load(raw)
  → verify magic + crc
  → while (formatVersion < CURRENT) apply Migrations[formatVersion]   // sequential
  → deserialize to SaveModel
  → cross-check content references (missing skills/items/mods → report, don't throw)
  → rebuild runtime state (derived stats, tree validity, equipment)
```

```csharp
interface ISaveMigration
{
    int FromVersion { get; }
    int ToVersion   { get; }
    JsonObject Apply(JsonObject payload);   // must be pure and idempotent
}
```

**Rules**
1. Migrations are **append-only** — never edit an existing migration after release.
2. Every migration ships with a **golden-file test** (old save fixture → expected new save).
3. A save from a *newer* format than the build → refuse with a clear message (no downgrade).
4. Migration failure leaves the original file untouched.

### 4.3 Content-reference tolerance

If a save references content that no longer exists (removed skill, deleted mod):

| Missing reference | Behaviour |
|-------------------|-----------|
| Skill / support gem | slot cleared, item returned to inventory |
| Passive node | node un-taken, points refunded |
| Item instance | item removed, `saveWarnings[]` records it |
| Entire mod | game loads, banner warns, affected content disabled |

Never hard-crash on missing content — this is what makes saves mod-safe.

---

## 5. WRITE & READ FLOW

### 5.1 Safe-point only

Saves are written **only** outside active combat ticks:
- on area transition,
- on explicit player save,
- on quit,
- on autosave timer (§7).

Mid-combat serialization is out of slice — it would require snapshotting the whole combat
aggregate plus RNG state every tick.

### 5.2 Write sequence (crash-safe)

```
1. serialize SaveModel → JSON → gzip → bytes
2. compute crc32
3. write to save_XX.dat.tmp
4. flush + fsync tmp file
5. atomically replace save_XX.dat (File.Replace / rename)
6. keep save_XX.dat.bak = previous file (one generation)
```

A crash at any step leaves either the old file or the new file intact — never a torn one.

### 5.3 Read sequence

```
1. read header → check magic (fail: "not a save file")
2. check formatVersion ≤ CURRENT (fail: "save from newer version")
3. verify crc32 (fail: offer .bak restore)
4. run migrations
5. gunzip + JSON parse → SaveModel
6. rebuild runtime state; collect warnings
7. return (SaveModel, SaveWarnings[])
```

---

## 6. INTEGRITY & FAILURE HANDLING

| Failure | Response |
|---------|----------|
| Bad magic | reject with message; do not overwrite |
| CRC mismatch | auto-restore `.bak` if valid; else keep file, report path |
| JSON parse error after migration | keep original file; write error report next to save; offer `.bak` |
| Disk full | abort before step 4; previous save remains |
| Save dir missing | create on first write |

Save directory (Windows): `%APPDATA%/<GameName>/saves/` — never the install directory.

---

## 7. SLOTS & AUTOSAVE

| Item | Value |
|------|-------|
| Manual slots | **3** (`save_1.dat` … `save_3.dat`) + `SAVE_META` index listing name/level/playtime per slot |
| Autosave | 1 rolling slot (`save_auto.dat`), written on area transition and every **5 minutes** of game clock |
| Backup | 1 generation (`.bak`) per slot |
| Quicksave | not in slice |

`SAVE_META` is rewritten with the same atomic sequence so slot previews never go stale.

---

## 8. SECURITY NOTES

- Saves are **not** a trust boundary: all loaded values are clamped and re-validated on load
  (levels ≤ 80, point pools recomputed, item affixes checked against `05` enums).
- Checksum guards against corruption, not against editing — editing is tolerated (single-player,
  mod-friendly by design). Out of slice: signature key, tamper detection.

---

## 9. TEST CASES

| # | Case | Expected |
|---|------|----------|
| S1 | Save → load → compare | character, items, passives, RNG state, game clock all identical |
| S2 | Derived stats before vs after load | identical (recomputed, never stored) |
| S3 | Load save with `formatVersion` 0 (fixture) | migration chain runs, golden output matches |
| S4 | Load save from `formatVersion` 99 | rejected with "newer version" message |
| S5 | Corrupt payload byte | CRC fails → `.bak` restored automatically |
| S6 | Kill process during write | previous save still loads (atomic replace) |
| S7 | Save references deleted skill | slot cleared + warning; no crash |
| S8 | Save references unknown passive node | node refunded, points restored |
| S9 | Save with 999 attribute points (hand-edited) | clamped to legal maximum on load |
| S10 | Load in build without an active mod | banner warns; rest of save loads |
| S11 | Autosave during combat tick | deferred to next safe point |
| S12 | 1000 save/load cycles | no handle leaks, no file growth (fixed-size generations) |

---

*Document maintained by development team. Created: 2026-01-05. Closes gap B2 of `00_Index_and_Decision_Log.md`.*
