import { afterEach, describe, expect, it, vi } from "vitest";
import type { MapTerrainSnapshot, MonsterTickDto, VisualPingDto, WorldTickSnapshot } from "../api/types";
import { createRenderState, screenToWorld, worldToScreen } from "../game/isoRenderer";
import { renderEntityLayer } from "../game/render/entityLayer";
import { drawBreakable, renderPropLayer } from "../game/render/propLayer";
import type { Palette } from "../game/render/terrainLayer";
import { VFX_ACCENTS, VFX_ARCANE_PALETTE, VFX_PALETTES, getCanvasTheme } from "../game/render/themeTokens";
import { getClientDecor } from "../game/render/clientDecor";
import { renderAtmosphereLayer } from "../game/render/atmosphereLayer";
import { DEFAULT_GAME_SETTINGS } from "../game/gameSettings";
import { SkillVfxSystem } from "../game/skillVfx";
import {
  getSoundSettings,
  playSfx,
  resolveCue,
  setAmbienceVolume,
  setMusicVolume,
  setSoundMuted,
  setSoundVolume,
} from "../game/soundEngine";

describe("isoMath coordinate transforms", () => {
  it("round-trips world -> screen -> world accurately", () => {
    const cam = { x: 14.5, y: 22.25 };
    const world = { x: 19.75, y: 17.5 };
    const screen = worldToScreen(world, cam, 1280, 720, 1.15, 0.5);
    const back = screenToWorld(screen.x, screen.y, cam, 1280, 720, 1.15, 0.5);
    expect(back.x).toBeCloseTo(world.x, 5);
    expect(back.y).toBeCloseTo(world.y, 5);
  });
});

describe("prop rendering and map DTO additions", () => {
  it("initializes breakable shatter tracking and debris state", () => {
    const state=createRenderState();
    expect(state.brokenBreakableIds.size).toBe(0);
    expect(state.seenUnbrokenBreakableIds.size).toBe(0);
    expect(state.debrisParticles).toEqual([]);
  });
  it("generates deterministic client decor on populated maps", () => {
    const terrain={areaSeed:33,areaId:"AR10",width:16,height:16,originX:0,originY:0} as MapTerrainSnapshot;
    const tiles=new Uint8Array(256).fill(1);
    const a=getClientDecor(terrain,tiles), b=getClientDecor(terrain,tiles);
    expect(a).toEqual(b); expect(a.length).toBeGreaterThanOrEqual(60); expect(a.length).toBeLessThanOrEqual(95);
  });
  it("safely renders atmosphere and breakables for representative areas",()=>{
    const grad={addColorStop:vi.fn()};
    const ctx={save:vi.fn(),restore:vi.fn(),createRadialGradient:vi.fn(()=>grad),fillRect:vi.fn(),beginPath:vi.fn(),ellipse:vi.fn(),arc:vi.fn(),fill:vi.fn(),moveTo:vi.fn(),lineTo:vi.fn(),closePath:vi.fn(),stroke:vi.fn(),rect:vi.fn(),fillText:vi.fn(),measureText:vi.fn(()=>({width:10})),setLineDash:vi.fn()} as unknown as CanvasRenderingContext2D;
    for(const areaId of ["AR01","AR02","AR03","AR04","AR10","AR11"]){expect(()=>renderAtmosphereLayer(ctx,200,100,1,{areaId} as MapTerrainSnapshot,DEFAULT_GAME_SETTINGS)).not.toThrow();}
    vi.stubGlobal("Image", class { src = ""; onload: (() => void) | null = null; onerror: (() => void) | null = null; });
    try { expect(()=>drawBreakable(ctx,{id:"box",breakableType:"BREAK_CRATE",position:{x:0,y:0},isBroken:false},{x:20,y:20},DEFAULT_GAME_SETTINGS,1)).not.toThrow(); }
    finally { vi.unstubAllGlobals(); }
  });
  it("safely renders empty and populated props with typed terrain and monster rarity", () => {
    const monster: MonsterTickDto = {
      id: "rare-1", templateId: "MONSTER_TEST", name: "Rare Beast", kind: "Monster", rarity: "Rare",
      level: 1, position: { x: 1, y: 1 }, health: 10, maxHealth: 10, isImmuneToDamage: false,
      dotCount: 0, bossPhase: 0,
    };
    const terrain = {
      props: [{ id: "rock-1", propType: "PROP_BOULDER", position: { x: 1, y: 1 }, scale: 1,
        blocksMovement: true, collisionRadius: 0.5 }],
    } as MapTerrainSnapshot;
    expect(terrain.props?.[0].propType).toBe("PROP_BOULDER");
    expect(monster.rarity).toBe("Rare");

    const ctx = {
      save: vi.fn(), restore: vi.fn(), beginPath: vi.fn(), ellipse: vi.fn(), fill: vi.fn(),
      moveTo: vi.fn(), lineTo: vi.fn(), closePath: vi.fn(), stroke: vi.fn(),
    } as unknown as CanvasRenderingContext2D;
    vi.stubGlobal("Image", class { src = ""; onload: (() => void) | null = null; onerror: (() => void) | null = null; });
    const w2s = (pt: { x: number; y: number }) => pt;
    expect(() => renderPropLayer(ctx, 100, 100, 0, { ...terrain, props: [] }, DEFAULT_GAME_SETTINGS,
      { x: 0, y: 0 }, 1, w2s)).not.toThrow();
    expect(() => renderPropLayer(ctx, 100, 100, 0, terrain, DEFAULT_GAME_SETTINGS,
      { x: 0, y: 0 }, 1, w2s)).not.toThrow();
    expect(ctx.beginPath).toHaveBeenCalled();
    vi.unstubAllGlobals();
  });

  it("unified Y-sorts props/entities, fades occluding props, and emits shatter debris", () => {
    const grad = { addColorStop: vi.fn() };
    const callOrder: string[] = [];
    const alphas: number[] = [];
    let currentAlpha = 1;
    const ctx = {
      save: vi.fn(),
      restore: vi.fn(() => { currentAlpha = 1; }),
      translate: vi.fn(),
      scale: vi.fn(),
      createRadialGradient: vi.fn(() => grad),
      beginPath: vi.fn(),
      ellipse: vi.fn((x: number, y: number) => callOrder.push(`ellipse:${x.toFixed(0)},${y.toFixed(0)}`)),
      arc: vi.fn((x: number, y: number) => callOrder.push(`arc:${x.toFixed(0)},${y.toFixed(0)}`)),
      moveTo: vi.fn(),
      lineTo: vi.fn(),
      closePath: vi.fn(),
      fill: vi.fn(() => alphas.push(currentAlpha)),
      stroke: vi.fn(),
      strokeRect: vi.fn(),
      rect: vi.fn(),
      fillRect: vi.fn(),
      fillText: vi.fn(),
      drawImage: vi.fn(),
      measureText: vi.fn(() => ({ width: 20 })),
      setLineDash: vi.fn(),
      get globalAlpha() { return currentAlpha; },
      set globalAlpha(v: number) { currentAlpha = v; },
    } as unknown as CanvasRenderingContext2D;

    vi.stubGlobal("Image", class { src = ""; onload: (() => void) | null = null; onerror: (() => void) | null = null; });
    try {
      const state = createRenderState();
      state.smoothPlayer = { x: 5, y: 5 }; // depth 10
      const terrain = {
        props: [{
          id: "prop-front", propType: "PROP_BOULDER",
          position: { x: 5.1, y: 5.1 }, // depth 10.2 > playerDepth 10, overlaps player screen point
          scale: 1, blocksMovement: true, collisionRadius: 0.5,
        }],
      } as MapTerrainSnapshot;
      const baseTick = {
        player: { id: "hero", name: "Hero", archetype: "VANGUARD", level: 1, position: { x: 5, y: 5 }, health: 100, maxHealth: 100, isAlive: true },
        monsters: [{
          id: "mob-back", templateId: "MONSTER_TEST", name: "Back Mob", kind: "Monster", rarity: "Normal",
          level: 1, position: { x: 1, y: 1 }, health: 10, maxHealth: 10, isImmuneToDamage: false, dotCount: 0, bossPhase: 0,
        }],
        visualPings: [],
        floatingNumbers: [],
        breakables: [{ id: "crate-1", breakableType: "BREAK_CRATE", position: { x: 3, y: 3 }, isBroken: false }],
      } as unknown as WorldTickSnapshot;
      const npcs = [{ id: "npc-1", name: "Smith", worldX: 4, worldY: 4, spriteId: "NPC_SMITH", faction: "Hearthfall" }];
      const pal = { mote: getCanvasTheme().textMuted } as Palette;
      // Map world coords to deterministic screen coords so order checks are unambiguous.
      const w2s = (pt: { x: number; y: number }) => ({ x: pt.x * 10, y: pt.y * 10 });

      renderEntityLayer(ctx, 400, 300, 0.016, 1, baseTick, state, DEFAULT_GAME_SETTINGS, { x: 0, y: 0 }, 32, 16, pal, npcs as never, undefined, w2s, terrain);

      expect(state.seenUnbrokenBreakableIds.has("crate-1")).toBe(true);
      expect(state.brokenBreakableIds.size).toBe(0);
      expect(state.debrisParticles.length).toBe(0);

      // Lower-depth monster (x=1,y=1 -> 10,10) must draw before higher-depth player (x=5,y=5 -> 50,50).
      const mobIdx = callOrder.findIndex((c) => c === "arc:10,10");
      const heroIdx = callOrder.findIndex((c) => c === "arc:50,50");
      expect(mobIdx).toBeGreaterThanOrEqual(0);
      expect(heroIdx).toBeGreaterThan(mobIdx);

      // Prop at (5.1, 5.1) overlaps player at (5, 5) with depth > playerDepth -> rendered with alpha 0.45.
      expect(alphas).toContain(0.45);

      // Frame 2: crate shatters (isBroken: false -> true) -> emits 6-8 debris particles and updates tracking sets.
      const shatteredTick = {
        ...baseTick,
        breakables: [{ id: "crate-1", breakableType: "BREAK_CRATE", position: { x: 3, y: 3 }, isBroken: true }],
      } as unknown as WorldTickSnapshot;
      renderEntityLayer(ctx, 400, 300, 0.016, 1.1, shatteredTick, state, DEFAULT_GAME_SETTINGS, { x: 0, y: 0 }, 32, 16, pal, npcs as never, undefined, w2s, terrain);

      expect(state.seenUnbrokenBreakableIds.has("crate-1")).toBe(false);
      expect(state.brokenBreakableIds.has("crate-1")).toBe(true);
      expect(state.debrisParticles.length).toBeGreaterThanOrEqual(6);
      expect(state.debrisParticles.length).toBeLessThanOrEqual(8);
    } finally {
      vi.unstubAllGlobals();
    }
  });
});

describe("soundEngine caching and pooling", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("caches settings in memory without re-reading storage and persists each channel", () => {
    const storage = new Map<string, string>();
    const getItem = vi.fn((k: string) => storage.get(k) ?? null);
    const setItem = vi.fn((k: string, v: string) => {
      storage.set(k, v);
    });
    vi.stubGlobal("localStorage", { getItem, setItem });

    setSoundMuted(false);
    setSoundVolume(0.6);
    setMusicVolume(0.2);
    setAmbienceVolume(1.7);
    expect(getSoundSettings()).toEqual({ volume: 0.6, muted: false, music: 0.2, ambience: 1 });
    const readsAfterInit = getItem.mock.calls.length;
    expect(getSoundSettings().volume).toBe(0.6);
    expect(getItem.mock.calls.length).toBe(readsAfterInit);
    expect(storage.get("ashwalker_music_volume")).toBe("0.2");
  });

  it("resolves cues: server hit/kill keys are replaced by impact-timed client cues, unknown SFX fall back to wav", () => {
    expect(resolveCue("SFX_HIT_PHYS")).toBeNull();
    expect(resolveCue("SFX_LOOT_DROP")).toBeNull();
    expect(resolveCue("SFX_BOSS_PHASE")?.files).toEqual(["sfx/phase_change.ogg"]);
    expect(resolveCue("STEP_GRASS")?.files).toHaveLength(4);
    expect(resolveCue("SFX_NEW_THING")?.files).toEqual(["SFX_NEW_THING.wav"]);
    expect(resolveCue("NOT_A_CUE")).toBeNull();
  });

  it("never throws when Web Audio is unavailable", () => {
    expect(() => playSfx("IMPACT")).not.toThrow();
  });
});

describe("SkillVfxSystem & VFX theme tokens", () => {
  it("handles sequenced pings, deduplicates ingest, and decays hitFlash after impact", () => {
    const vfx = new SkillVfxSystem();
    const basePing: VisualPingDto = {
      center: { x: 4, y: 2 },
      radiusMeters: 2,
      damageType: "Fire",
      isBeneficial: true,
      remainingSeconds: 0.75,
      totalSeconds: 0.75,
      skillId: "UNKNOWN_SKILL",
      origin: { x: 0, y: 0 },
      impactDelaySeconds: 0,
      hitTargetIds: ["mob-1"],
      hitPositions: [{ x: 4, y: 2 }],
      anyCritical: false,
      sequence: 0,
    };

    expect(vfx.handles(basePing)).toBe(false);
    expect(vfx.handles({ ...basePing, sequence: undefined })).toBe(false);

    const sequenced: VisualPingDto = { ...basePing, sequence: 7 };
    expect(vfx.handles(sequenced)).toBe(true);

    vfx.ingest([sequenced, sequenced]);
    vfx.update(0.016);
    const flashOnImpact = vfx.hitFlash("mob-1");
    expect(flashOnImpact).toBeGreaterThan(0);

    // Re-ingesting the same sequence must not retrigger flash.
    vfx.update(0.2);
    expect(vfx.hitFlash("mob-1")).toBe(0);
    vfx.ingest([sequenced]);
    vfx.update(0.016);
    expect(vfx.hitFlash("mob-1")).toBe(0);
  });

  it("keeps all centralized VFX palettes in valid #rrggbb format", () => {
    const hex6 = /^#[0-9a-fA-F]{6}$/;
    for (const pal of [...Object.values(VFX_PALETTES), VFX_ARCANE_PALETTE]) {
      expect(pal.core).toMatch(hex6);
      expect(pal.mid).toMatch(hex6);
      expect(pal.dark).toMatch(hex6);
    }
    for (const color of Object.values(VFX_ACCENTS)) {
      expect(color).toMatch(hex6);
    }
    const theme=getCanvasTheme(); for(const key of ["tileRoad","tileSanctum","tileShallowWater","frostGlow","acidGlow","chasmGlow","ambushBeacon"] as const) expect(theme[key]).toMatch(hex6);
  });
});
