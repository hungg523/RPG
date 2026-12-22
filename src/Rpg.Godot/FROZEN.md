# Godot Desktop Prototype — FROZEN (Web-First)

This project (`src/Rpg.Godot`) is **frozen** as part of the Web-First architecture decision.

- **Active online client:** `web-client/` (React + TypeScript + Vite connecting to `Rpg.Api` over REST & SignalR).
- **Build contract:** `Rpg.Godot` remains in `Rpg.sln` and must keep compiling cleanly against `Rpg.Core`, `Rpg.Content`, and `Rpg.Application`.
- **Feature policy:** Do not add new online features, gameplay logic, or UI workflows here. Pure .NET asset manifests and UI layout definitions live under `src/Rpg.Content/Assets/`, and `src/Rpg.Simulator` no longer references `Rpg.Godot`.
- **Allowed changes:** Thin adapter shims, compile fixes for upstream API changes, and IP compliance cleanups only.
