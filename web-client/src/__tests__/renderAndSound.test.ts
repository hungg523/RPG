import { afterEach, describe, expect, it, vi } from "vitest";
import type { MapTerrainSnapshot, MonsterTickDto, VisualPingDto } from "../api/types";
import { createRenderState, screenToWorld, worldToScreen } from "../game/isoRenderer";
import { drawBreakable, renderPropLayer } from "../game/render/propLayer";
import { VFX_ACCENTS, VFX_ARCANE_PALETTE, VFX_PALETTES, getCanvasTheme } from "../game/render/themeTokens";
import { getClientDecor } from "../game/render/clientDecor";
import { renderAtmosphereLayer } from "../game/render/atmosphereLayer";
import { DEFAULT_GAME_SETTINGS } from "../game/gameSettings";
import { SkillVfxSystem } from "../game/skillVfx";
import { getSoundSettings, playSfx, setSoundMuted, setSoundVolume } from "../game/soundEngine";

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
});

describe("soundEngine caching and pooling", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("caches settings in memory without re-reading storage and reuses pooled Audio instances", () => {
    const storage = new Map<string, string>();
    const getItem = vi.fn((k: string) => storage.get(k) ?? null);
    const setItem = vi.fn((k: string, v: string) => {
      storage.set(k, v);
    });
    vi.stubGlobal("localStorage", { getItem, setItem });

    const instances: Array<{ volume: number; currentTime: number; paused: boolean; ended: boolean; play: () => Promise<void> }> = [];
    class FakeAudio {
      volume = 1;
      currentTime = 0;
      paused = true;
      ended = false;
      play = vi.fn(() => {
        this.paused = true;
        return Promise.resolve();
      });
      constructor() {
        instances.push(this);
      }
    }
    vi.stubGlobal("Audio", FakeAudio);

    setSoundMuted(false);
    setSoundVolume(0.6);
    expect(getSoundSettings()).toEqual({ volume: 0.6, muted: false });
    const readsAfterInit = getItem.mock.calls.length;
    expect(getSoundSettings()).toEqual({ volume: 0.6, muted: false });
    expect(getItem.mock.calls.length).toBe(readsAfterInit);

    const nowSpy = vi.spyOn(Date, "now");
    nowSpy.mockReturnValue(1000);
    playSfx("SFX_HIT_PHYS");
    nowSpy.mockReturnValue(1200);
    playSfx("SFX_HIT_PHYS");

    expect(instances.length).toBe(1);
    expect(instances[0].volume).toBeCloseTo(0.6, 5);
    expect(instances[0].play).toHaveBeenCalledTimes(2);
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
