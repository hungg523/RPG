# Ashen Reach ARPG (Ashwalker Chronicles)

A deterministic, 60 Hz dark-fantasy isometric action RPG monorepo built on a single **.NET 8** simulation core shared across three runtimes:

- **Godot 4.3 (.NET)** desktop client (`src/Rpg.Godot`)
- **ASP.NET Core + SignalR** multiplayer backend (`src/Rpg.Api`)
- **React 18 + TypeScript + Vite** isometric web client (`web-client/`)

All combat math, loot generation, procedural maps, skill specialization, crafting, and persistence live in shared libraries (`Rpg.Core`, `Rpg.Content`, `Rpg.Application`) so desktop, web, server, and balance benchmarks execute identical rules.

---

## Core Features

### Deterministic 60 Hz Combat & Simulation
- Fixed-timestep simulation backed by `SeededRng` for reproducible combat, loot rolls, and benchmarks.
- Standardized 9-stage damage pipeline: **Base → More/Less → Increased/Reduced → Conversion → Resistance → Penetration → Crit → Ailments → Additive**.
- Resistance caps enforced by target kind (Player `[-50%, +50%]`, Enemy `[-50%, +75%]`), 200% critical multiplier with crit avoidance, DoT stacking, status effects, area hazards, and multi-phase boss AI.
- Respawn checkpoint grace protection (`IsImmuneToDamage`) with safe monster separation and automatic boss encounter reset on wipe.

### Skill Composition & Fishbone Specialization
- **Active + Support Linking**: 10 active skills (`SKL001`–`SKL010`) and 12 support gems (`SUP001`–`SUP012`) validated through tag compatibility rules across an 8-slot skill bar.
- **Fishbone Specialization Tree**: 30 specialization nodes (10 per core class skill: `SKL001`, `SKL004`, `SKL006`) featuring spine prerequisites, mutually exclusive apex transmuters, damage conversion, projectile/pierce/AoE/CDR scaling, and cascading refunds.
- **Socketable Gem Components**: 8 original item components (`CMP001`–`CMP008`) that apply both gear stats and core-skill mutations when socketed into equipped items.

### Itemization, Loot & Crafting
- 30 base items across 10 equipment slots (`MainHand`, `OffHand`, `Helm`, `Chest`, `Gloves`, `Boots`, `Amulet`, `RingLeft`, `RingRight`, `Quiver`) with Weapon Set I/II support and a 12×8 inventory grid.
- Local vs. global affix scoping with tiered roll ranges, 6 Unique items (`UNI001`–`UNI006`), and 6 target-farmable original Monster Infrequents (`MI001`–`MI006`).
- 6 currency crafting orbs: **Transmutation**, **Alteration**, **Regal**, **Alchemy**, **Chaos** (rerolls Rare affixes while preserving MI implicits and socketed Components), and **Exalted**.

### Procedural World, Progression & Localization
- 14 authored areas (`AR01`–`AR14`) spanning campaign intro, hub, acts, and endgame tiers, paired with 5 procedural map layouts.
- Devotion Shrines granting bonus passive points, destructible secret walls, treasure troves, waypoints, boss-locked arenas, and fog-of-war minimap exploration.
- Passive constellation tree, Physique/Cunning/Spirit-style attribute allocation, achievements, codex/lore entries, and bilingual **English (`en`) / Vietnamese (`vi`)** localization.

### Multiplayer Server & Isometric Web Client
- JWT bearer authentication with refresh token rotation, multi-channel instance management, and SQLite persistence via Entity Framework Core (swappable to PostgreSQL).
- Real-time SignalR hub (`/hubs/game`) streaming simulation snapshots, combat events, party state, and channel chat.
- Social & economy features: parties (invite, kick, warp to leader), shared account stash, player marketplace (list, buy, cancel, claim payouts), and leaderboards.
- Browser-based React 18 isometric Canvas client with custom minimap renderer, Web Audio SFX engine, drag/drawer UI panels, and full catalog integration.

---

## Architecture & Module Map

```mermaid
flowchart TD
    Core["Rpg.Core\n(Deterministic 60Hz Engine)"]
    Content["Rpg.Content\n(Catalog, Schemas, Original Extensions)"]
    App["Rpg.Application\n(GameSessionController, Actors, Party, Channels)"]
    Api["Rpg.Api\n(ASP.NET Core, SignalR, EF Core SQLite)"]
    Godot["Rpg.Godot\n(Godot 4.3 C# Desktop Client)"]
    Sim["Rpg.Simulator\n(Exporter, L1-L4 Validator, Balance Sim)"]
    Web["web-client/\n(React 18 + TS + Vite Canvas Client)"]

    Content --> Core
    App --> Core
    App --> Content
    Api --> App
    Api --> Content
    Api --> Core
    Godot --> App
    Godot --> Content
    Godot --> Core
    Sim --> Godot
    Sim --> App
    Sim --> Content
    Sim --> Core
    Web -. "REST + SignalR + /assets" .-> Api
```

| Path | Responsibility |
| :--- | :--- |
| `src/Rpg.Core` | Pure .NET 8 deterministic simulation engine (combat, modifiers, AI, items, crafting, Fishbone skill tree, procedural maps, save models). |
| `src/Rpg.Content` | Central `ContentRegistry`, JSON serializer/schema exporter, `SliceCatalogFactory`, and `CatalogExtensionFactory` (original Components, MIs, Orbs). |
| `src/Rpg.Application` | Headless `GameSessionController`, runtime actor loop, `ChannelDirectory`, `PartyDirectory`, and snapshot DTOs/mappers. |
| `src/Rpg.Api` | Minimal API REST endpoints, `GameHub` SignalR server, JWT auth, rate limiting, CORS, EF Core SQLite persistence, and static `/assets` hosting. |
| `src/Rpg.Godot` | Godot 4.3 C# presentation layer: 2D isometric arena, 10+ split-dock UI screens, `AssetRegistry`, `ProceduralAssetExporter`, and screenshot/grid overlay tools. |
| `src/Rpg.Simulator` | CLI tool for exporting JSON schemas/catalogs, running L1–L4 content validation, executing deterministic balance benchmarks, and exporting UI layout manifests. |
| `web-client/` | React 18 + TypeScript + Vite client consuming `Rpg.Api` REST endpoints and SignalR streams. |
| `tools/` | Standalone Python + Pillow scripts for generating and slicing original sprite sheets, icons, tilesets, and props. |
| `tests/Rpg.Tests` | Unit and contract tests for simulation, crafting, Fishbone tree, procedural maps, original catalog/asset exporters, and UI layout invariants. |
| `tests/Rpg.Api.Tests` | End-to-end integration tests for auth, persistence isolation, SignalR loop, parties, shared stash, and marketplace flows. |
| `assets/` | Original PNG artwork (icons, combatants, props, tilesets, UI frames) and WAV SFX plus `asset_manifest.json` and `tilesets/tileset_manifest.json`. |
| `data/` & `schemas/` | Exported canonical catalog data and JSON Schemas. |
| `docs/` | Full technical design, combat math, narrative, scene, and traceability specifications (`00`–`26` + `R1`). |

> **Layering invariant**: Keep all gameplay rules and RNG inside `Rpg.Core` and `Rpg.Application`. Clients (`Rpg.Godot`, `web-client/`) and transport layers (`Rpg.Api`) never duplicate combat or crafting formulas.

---

## Prerequisites

| Tool | Version | Required For |
| :--- | :--- | :--- |
| **.NET SDK** | `8.0+` | All C# projects, API server, Simulator, tests |
| **Node.js & npm** | `18+` | `web-client/` React + Vite frontend |
| **Godot (.NET / Mono)** | `4.3` | Optional — running/editing the desktop client (`project.godot`) |
| **Python + Pillow** | `3.10+` | Optional — running asset tooling in `tools/` |

---

## Quick Start

### 1. Run the Multiplayer API Server

```bash
dotnet run --project src/Rpg.Api
```

- Base URL: `http://localhost:5080`
- Swagger UI: `http://localhost:5080/swagger`
- Health check: `http://localhost:5080/health`
- SignalR hub: `ws://localhost:5080/hubs/game`
- Shared assets: `http://localhost:5080/assets/...`

In `Development`, the server configures a fallback local JWT signing key and initializes `rpg_server.db` automatically via EF Core SQLite. For non-development environments, configure `Jwt:SigningKey` (minimum 32 characters) and `ConnectionStrings:DefaultConnection`.

### 2. Run the React Isometric Web Client

In a second terminal (while `Rpg.Api` is running on port `5080`):

```bash
npm --prefix web-client install
npm --prefix web-client run dev
```

- Dev URL: `http://localhost:5174`
- Vite proxies `/api`, `/hubs` (WebSockets), and `/assets` directly to `http://localhost:5080`.

### 3. Run the Godot 4.3 Desktop Client

1. Open `project.godot` in **Godot 4.3 (.NET)**.
2. Build the C# solution inside Godot (or run `dotnet build src/Rpg.Godot/Rpg.Godot.csproj`).
3. Press **F5** to launch (`1920×1080` canvas viewport, default scene `src/Rpg.Godot/UI/ScreenPreviewGallery.tscn`).

Built-in UI inspection hotkeys across Godot screens:
- `F11`: Toggle 8/32/64 px grid overlay, 24 px safe-margin border, and control rect inspector.
- `F12`: Save a clean `1920×1080` screenshot to `screenshots/`.
- `Shift + F12`: Capture clean PNG + cropped panel PNGs + live `.layout.json`.

### 4. Run the Simulator & Content CLI

```bash
# Run all tasks (export data, validate L1-L4, run balance sim, export UI layouts)
dotnet run --project src/Rpg.Simulator

# Or invoke individual flags:
dotnet run --project src/Rpg.Simulator -- --export-data
dotnet run --project src/Rpg.Simulator -- --validate
dotnet run --project src/Rpg.Simulator -- --sim
dotnet run --project src/Rpg.Simulator -- --export-ui-layouts
```

| Flag | Output |
| :--- | :--- |
| `--export-data` | Writes `schemas/`, `data/`, `assets/asset_manifest.json`, and `assets/tilesets/tileset_manifest.json` without overwriting existing artwork. |
| `--validate` | Runs L1 Schema, L2 Cross-Reference, L3 Semantic, and L4 Lint validation against `data/`. |
| `--sim` | Runs deterministic 60 Hz balance benchmarks (seed `42`) and writes `report.json`. |
| `--export-ui-layouts` | Exports canonical UI layout manifests for 80%, 100%, and 120% scales into `screenshots/layouts/`. |

---

## API & SignalR Reference

| Group | Route Prefix | Purpose |
| :--- | :--- | :--- |
| **Health** | `GET /health` | Server status and active instance count. |
| **Auth** | `/api/v1/auth` | `POST /register`, `/login`, `/refresh`, `/logout`, `GET /me`. |
| **Catalog & Locale** | `/api/v1` | `GET /catalog`, `GET /locale/{lang}` (`en` / `vi`). |
| **Channels** | `/api/v1/channels` | `GET /`, `GET /{channelId}`. |
| **Characters** | `/api/v1/characters` | `GET /`, `POST /`, `DELETE /{characterId}`. |
| **Instances & Actions** | `/api/v1/instances` | Enter/save instance, switch channel, chat history, state snapshot, equip/unequip, craft orbs, attach components, allocate attributes/passives/fishbone nodes, slot skills, waypoints, respawn. |
| **Party** | `/api/v1/party` | `GET /me`, `POST /create`, `/invite`, `/respond`, `/leave`, `/kick`, `/warp-to-leader`. |
| **Stash** | `/api/v1/stash`, `/api/v1/instances/{id}/stash/*` | Read shared account stash; deposit and withdraw items. |
| **Marketplace** | `/api/v1/market`, `/api/v1/instances/{id}/market/*` | Browse listings, view payouts, list/buy/cancel items, claim payouts. |
| **Leaderboard** | `GET /api/v1/leaderboard` | Ranked player progression snapshots. |
| **SignalR Hub** | `/hubs/game` | Real-time gameplay loop, movement/skill commands, snapshots, party & chat events. |

---

## Testing, Validation & Build Gates

Run the full verification suite before committing changes:

```bash
# 1. Build and run all unit + API integration tests
dotnet test Rpg.sln --verbosity minimal

# (If a running Debug instance of Rpg.Api.exe locks bin/Debug, run in Release:)
dotnet test Rpg.sln -c Release --verbosity minimal

# 2. Validate content catalog (L1-L4)
dotnet run --project src/Rpg.Simulator -- --validate

# 3. Type-check and build the React web client
npm --prefix web-client run build

# 4. Run the repository originality / IP compliance grep gate defined in .project-rule.md §4 (must return no output)
```

---

## Asset Pipeline & Originality Policy

- All textures, sprites, icons, tilesets, UI frames, audio effects, component definitions, and lore shipped in this repository are **original assets**.
- Python scripts in `tools/` (`generate_original_assets.py`, `slice_generated_sheets.py`, `slice_extra_assets.py`) handle offline asset generation and sheet slicing.
- `AssetRegistry.ExportManifestToDirectory` invokes `ProceduralAssetExporter` with `overwriteExisting: false`, guaranteeing that curated artwork under `assets/` is never overwritten by procedural fallbacks when regenerating manifests.
- Third-party game assets, external install paths, proprietary archive/record formats, and third-party proper nouns are strictly prohibited outside comparative design research tables in `docs/`. See [`.project-rule.md`](.project-rule.md) for the complete policy.

---

## Design Specifications & Contributing

- **Authoritative Design Index**: [`docs/00_Index_and_Decision_Log.md`](docs/00_Index_and_Decision_Log.md) — index of specs `00`–`26` plus cross-cutting decision logs (`D-C##`, etc.).
- **Engineering Rules & IP Policy**: [`.project-rule.md`](.project-rule.md) — architecture boundaries, determinism rules, verification gates, and agent directives.
- **Commit Convention**: Follow **Conventional Commits** (`<type>(<scope>): <imperative lowercase English subject>`) with explicit targeted staging (`git add <paths>`). Never commit `bin/`, `obj/`, `.godot/`, `web-client/node_modules/`, `web-client/dist/`, `web-client/.vite/`, `*.tsbuildinfo`, or `*.db*` files.

---

## License

This project is licensed under the **MIT License** — see [`LICENSE`](LICENSE) for details.
