import type { MapTerrainSnapshot, NpcDto, Vec2Dto, WorldTickSnapshot } from "../../api/types";
import {
  getBiomeCliffImage,
  getBiomeGroundImage,
  getDecorImage,
  getLandmarkImage,
  getPropImage,
  getTilesetImage,
} from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import {
  BIOME_VISUAL_PROFILES,
  drawDirectionalShadow,
  drawGroundSkirt,
  resolveBiomeProfile,
  type BiomeProfileKey,
  type DecorFamily,
} from "./biomeVisuals";
import { ISO_HALF_W, drawDiamond, hitTestRect, tileAt, type RenderState } from "./isoMath";
import { BIOME_PALETTES, CANVAS_FONTS, getCanvasTheme, type BiomePalette } from "./themeTokens";

export type Palette = BiomePalette;
export const PALETTES: Record<string, BiomePalette> = BIOME_PALETTES;

const MAX_OFFSCREEN_DIM = 6144;
const LANDMARK_SCENE_KINDS = [
  "AmbushCaravan",
  "WardenOutpost",
  "ChoirRitualCircle",
  "SunkenReliquary",
  "FrozenRift",
  "BlightGrove",
  "ChasmAltar",
] as const;
const DECOR_FAMILIES: readonly DecorFamily[] = ["pebble", "crack", "tuft", "bone", "frost", "moss"];
const cliffImgBuffer: (HTMLImageElement | null)[] = [null, null, null];
const decorImgBuffers: Record<DecorFamily, (HTMLImageElement | null)[]> = {
  pebble: [null, null, null, null],
  crack: [null, null, null, null],
  tuft: [null, null, null, null],
  bone: [null, null, null, null],
  frost: [null, null, null, null],
  moss: [null, null, null, null],
};
const landmarkImgMap = new Map<string, HTMLImageElement | null>();

interface TerrainCache {
  canvas: HTMLCanvasElement;
  key: string;
  offsetX: number;
  offsetY: number;
  bakeZoom: number;
}

let terrainCache: TerrainCache | null = null;

function hashCell(u: number, v: number, seed: number): number {
  let h = (u * 374761393 + v * 668265263 + seed * 1442695041) | 0;
  h = ((h ^ (h >>> 13)) * 1274126177) | 0;
  return ((h ^ (h >>> 16)) >>> 0) % 100;
}

function hashFloat(u: number, v: number, seed: number): number {
  let h = (u * 2246822519 + v * 3266489917 + seed * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 15), 2246822507);
  h = Math.imul(h ^ (h >>> 13), 3266489909);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

function resolveInteractivePropId(id: string, kind: string, displayName: string): string {
  const token = `${id} ${kind} ${displayName}`;
  if (/flame.?vein/i.test(token)) return "PROP_FLAME_VEIN";
  if (/healing.?well|wellspring/i.test(token)) return "PROP_WELLSPRING";
  if (/well/i.test(token)) return "PROP_WELLSPRING";
  if (/vault|stash/i.test(token)) return "PROP_STASH_CHEST";
  if (/crucible|forge|anvil/i.test(token)) return "PROP_CRUCIBLE";
  if (/obelisk|spire|waygate/i.test(token)) return "PROP_SPIRE_GATE";
  if (/shrine/i.test(token)) return "PROP_SHRINE";
  if (/waypoint/i.test(token)) return "PROP_WAYPOINT";
  if (/resonance|dial/i.test(token)) return "PROP_RESONANCE_DIAL";
  if (/ambush|beacon/i.test(token)) return "PROP_EMBER_BRAZIER";
  if (/vein/i.test(token)) return "PROP_FLAME_VEIN";
  return "PROP_TREASURE";
}

function isWalkableFloor(t: number): boolean {
  return t === 1 || t === 4 || t === 7 || t === 8 || t === 9;
}

function isWallTile(t: number): boolean {
  return t === 2 || t === 6;
}

function traceDiamond(
  ctx: CanvasRenderingContext2D,
  p0: Vec2Dto,
  p1: Vec2Dto,
  p2: Vec2Dto,
  p3: Vec2Dto
): void {
  ctx.moveTo(p0.x, p0.y);
  ctx.lineTo(p1.x, p1.y);
  ctx.lineTo(p2.x, p2.y);
  ctx.lineTo(p3.x, p3.y);
  ctx.closePath();
}

function drawWallExtrusion(
  ctx: CanvasRenderingContext2D,
  t: number,
  p0: Vec2Dto,
  p1: Vec2Dto,
  p2: Vec2Dto,
  p3: Vec2Dto,
  halfW: number,
  halfH: number,
  zoom: number,
  showShadows: boolean,
  pal: Palette,
  wallImg: HTMLImageElement | null,
  secretWallImg: HTMLImageElement | null
): void {
  const theme = getCanvasTheme();
  const tex = t === 6 ? (secretWallImg ?? wallImg) : wallImg;
  const fill = pal.wall;

  if (!showShadows) {
    drawDiamond(ctx, p0, p1, p2, p3, fill, "rgba(0,0,0,0.08)");
    if (tex) {
      ctx.save();
      ctx.beginPath();
      traceDiamond(ctx, p0, p1, p2, p3);
      ctx.clip();
      ctx.globalAlpha = 0.62;
      ctx.drawImage(tex, p3.x, p0.y, halfW * 2, halfH * 2);
      ctx.restore();
    }
    return;
  }

  const capH = 20 * zoom;
  // Left shaded rock face
  ctx.fillStyle = theme.wallFaceLeft;
  ctx.beginPath();
  ctx.moveTo(p3.x, p3.y);
  ctx.lineTo(p2.x, p2.y);
  ctx.lineTo(p2.x, p2.y - capH);
  ctx.lineTo(p3.x, p3.y - capH);
  ctx.closePath();
  ctx.fill();

  // Right rock face
  ctx.fillStyle = theme.wallFaceRight;
  ctx.beginPath();
  ctx.moveTo(p2.x, p2.y);
  ctx.lineTo(p1.x, p1.y);
  ctx.lineTo(p1.x, p1.y - capH);
  ctx.lineTo(p2.x, p2.y - capH);
  ctx.closePath();
  ctx.fill();

  // Top plateau
  ctx.save();
  ctx.beginPath();
  ctx.moveTo(p0.x, p0.y - capH);
  ctx.lineTo(p1.x, p1.y - capH);
  ctx.lineTo(p2.x, p2.y - capH);
  ctx.lineTo(p3.x, p3.y - capH);
  ctx.closePath();
  ctx.fillStyle = t === 6 ? theme.interactableGold : fill;
  ctx.globalAlpha = t === 6 ? 0.44 : 0.96;
  ctx.fill();
  if (tex) {
    ctx.clip();
    ctx.globalAlpha = 0.52;
    ctx.drawImage(tex, p3.x, p0.y - capH, halfW * 2, halfH * 2);
  }
  ctx.restore();

  ctx.save();
  ctx.strokeStyle = theme.wallAoShadow;
  ctx.globalAlpha = 0.55;
  ctx.lineWidth = Math.max(0.8, zoom);
  ctx.beginPath();
  ctx.moveTo(p0.x, p0.y - capH);
  ctx.lineTo(p1.x, p1.y - capH);
  ctx.lineTo(p2.x, p2.y - capH);
  ctx.lineTo(p3.x, p3.y - capH);
  ctx.closePath();
  ctx.stroke();
  ctx.restore();
}

function drawFallbackSingleTile(
  ctx: CanvasRenderingContext2D,
  t: number,
  u: number,
  v: number,
  seed: number,
  p0: Vec2Dto,
  p1: Vec2Dto,
  p2: Vec2Dto,
  p3: Vec2Dto,
  halfW: number,
  halfH: number,
  zoom: number,
  showShadows: boolean,
  isBossDoorLocked: boolean,
  pal: Palette,
  biomeGroundImg: HTMLImageElement | null,
  floorImg: HTMLImageElement | null,
  floorAltImg: HTMLImageElement | null,
  wallImg: HTMLImageElement | null,
  secretWallImg: HTMLImageElement | null,
  bossDoorImg: HTMLImageElement | null,
  waterImg: HTMLImageElement | null,
  bridgeImg: HTMLImageElement | null
): void {
  const theme = getCanvasTheme();
  if (isWallTile(t)) {
    drawWallExtrusion(ctx, t, p0, p1, p2, p3, halfW, halfH, zoom, showShadows, pal, wallImg, secretWallImg);
    return;
  }

  let fill = pal.floor;
  let tex: HTMLImageElement | null = biomeGroundImg ?? (hashCell(u, v, seed) < 22 && floorAltImg ? floorAltImg : floorImg);
  if (t === 3) {
    fill = theme.tileWater;
    tex = waterImg ?? floorImg;
  } else if (t === 4) {
    fill = theme.tileBridge;
    tex = bridgeImg ?? floorImg;
  } else if (t === 5) {
    fill = isBossDoorLocked ? theme.tileBossLocked : theme.tileBossOpen;
    tex = bossDoorImg ?? wallImg;
  } else if (t === 7) {
    fill = theme.tileRoad;
  } else if (t === 8) {
    fill = theme.tileSanctum;
    tex = floorAltImg ?? tex;
  } else if (t === 9) {
    fill = theme.tileShallowWater;
    tex = waterImg ?? tex;
  }

  // Seamless fill without hard dark checkerboard border
  drawDiamond(ctx, p0, p1, p2, p3, fill, undefined);
  if (tex) {
    ctx.save();
    ctx.beginPath();
    traceDiamond(ctx, p0, p1, p2, p3);
    ctx.clip();
    ctx.globalAlpha = t === 5 ? 0.65 : t === 4 ? 0.56 : 0.78;
    ctx.drawImage(tex, p3.x, p0.y, halfW * 2, halfH * 2);
    ctx.restore();
  }
}

function getOrBuildTerrainCache(
  terrain: MapTerrainSnapshot,
  tiles: Uint8Array | null,
  halfW: number,
  halfH: number,
  zoom: number,
  pitch: number,
  showShadows: boolean,
  isBossDoorLocked: boolean,
  biomeKey: BiomeProfileKey,
  tilesetKey: string,
  pal: Palette,
  biomeGroundImg: HTMLImageElement | null,
  floorImg: HTMLImageElement | null,
  floorAltImg: HTMLImageElement | null,
  wallImg: HTMLImageElement | null,
  secretWallImg: HTMLImageElement | null,
  bossDoorImg: HTMLImageElement | null,
  waterImg: HTMLImageElement | null,
  bridgeImg: HTMLImageElement | null,
  cliffImgs: (HTMLImageElement | null)[],
  decorImgs: Record<DecorFamily, (HTMLImageElement | null)[]>,
  landmarkImgs: Map<string, HTMLImageElement | null>
): TerrainCache | null {
  if (typeof document === "undefined" || !tiles || terrain.width <= 0 || terrain.height <= 0) {
    return null;
  }

  const profile = BIOME_VISUAL_PROFILES[biomeKey];
  const mistPad = Math.ceil(profile.voidMistRadiusTiles * halfW * 0.75 + 24 * zoom);
  const capPad = Math.ceil(52 * zoom) + mistPad;
  const cacheW = Math.ceil((terrain.width + terrain.height) * halfW + mistPad * 2 + 8);
  const cacheH = Math.ceil((terrain.width + terrain.height) * halfH + capPad + mistPad + 8);
  if (cacheW > MAX_OFFSCREEN_DIM || cacheH > MAX_OFFSCREEN_DIM) {
    return null;
  }

  const cliffMask = cliffImgs.map((img) => (img ? "1" : "0")).join("");
  const decorCount = Object.values(decorImgs).reduce((acc, arr) => acc + arr.filter(Boolean).length, 0);
  const landmarkMask = LANDMARK_SCENE_KINDS.map((k) => (landmarkImgs.get(k) ? "1" : "0")).join("");

  const key = [
    terrain.areaId,
    terrain.areaSeed,
    biomeKey,
    zoom,
    pitch,
    showShadows ? 1 : 0,
    isBossDoorLocked ? 1 : 0,
    tilesetKey,
    biomeGroundImg ? 1 : 0,
    floorImg ? 1 : 0,
    floorAltImg ? 1 : 0,
    wallImg ? 1 : 0,
    secretWallImg ? 1 : 0,
    bossDoorImg ? 1 : 0,
    waterImg ? 1 : 0,
    bridgeImg ? 1 : 0,
    cliffMask,
    decorCount,
    landmarkMask,
    terrain.scenes?.length ?? 0,
  ].join("|");

  if (terrainCache && terrainCache.key === key) {
    return terrainCache;
  }

  const canvas = terrainCache?.canvas ?? document.createElement("canvas");
  canvas.width = cacheW;
  canvas.height = cacheH;
  const octx = canvas.getContext("2d");
  if (!octx) return null;

  const theme = getCanvasTheme();
  octx.clearRect(0, 0, cacheW, cacheH);
  const offsetX = terrain.height * halfW + mistPad + 4;
  const offsetY = capPad + 4;
  const w = terrain.width;
  const h = terrain.height;
  const seed = terrain.areaSeed;

  const localPoint = (wx: number, wy: number): Vec2Dto => {
    const dx = wx - terrain.originX;
    const dy = wy - terrain.originY;
    return {
      x: (dx - dy) * halfW + offsetX,
      y: (dx + dy) * halfH + offsetY,
    };
  };

  const getTileAtGrid = (gx: number, gy: number): number => {
    if (gx < 0 || gy < 0 || gx >= w || gy >= h) return 0;
    return tiles[gy * w + gx];
  };

  // --- PASS 1: Layered void edge mist backdrop along perimeter facing Void (0) ---
  if (typeof octx.createRadialGradient === "function") {
    const mistR = profile.voidMistRadiusTiles * halfW * 0.85;
    octx.save();
    for (let gy = 0; gy < h; gy++) {
      for (let gx = 0; gx < w; gx++) {
        const t = tiles[gy * w + gx];
        if (t === 0) continue;
        const touchesVoid =
          getTileAtGrid(gx - 1, gy) === 0 ||
          getTileAtGrid(gx + 1, gy) === 0 ||
          getTileAtGrid(gx, gy - 1) === 0 ||
          getTileAtGrid(gx, gy + 1) === 0;
        if (!touchesVoid || ((gx + gy) % 2 === 1 && hashCell(gx, gy, seed) > 48)) continue;
        const c = localPoint(terrain.originX + gx + 0.5, terrain.originY + gy + 0.5);
        const r = mistR * (0.78 + hashFloat(gx, gy, seed + 17) * 0.55);
        octx.save();
        octx.translate(c.x, c.y);
        octx.scale(1, 0.58);
        const g = octx.createRadialGradient(0, 0, r * 0.08, 0, 0, r);
        g.addColorStop(0, profile.tokens.voidMist);
        g.addColorStop(0.55, profile.tokens.voidMistMid);
        g.addColorStop(1, "rgba(0,0,0,0)");
        octx.globalAlpha = profile.voidMistDensity * 0.55;
        octx.fillStyle = g;
        octx.beginPath();
        octx.arc(0, 0, r, 0, Math.PI * 2);
        octx.fill();
        octx.restore();
      }
    }
    octx.restore();
  }

  // --- PASS 2: Seamless world-space ground (zero checkerboard / zero grid lines) ---
  octx.save();
  octx.beginPath();
  for (let gy = 0; gy < h; gy++) {
    const v = terrain.originY + gy;
    for (let gx = 0; gx < w; gx++) {
      const t = tiles[gy * w + gx];
      if (!isWalkableFloor(t)) continue;
      const u = terrain.originX + gx;
      traceDiamond(octx, localPoint(u, v), localPoint(u + 1, v), localPoint(u + 1, v + 1), localPoint(u, v + 1));
    }
  }
  octx.fillStyle = pal.floor;
  octx.fill();
  octx.clip();

  // Fill entire clipped ground with seamless world-space tiled biome ground texture
  const groundSource = biomeGroundImg ?? floorImg;
  if (groundSource && typeof octx.createPattern === "function") {
    const pattern = octx.createPattern(groundSource, "repeat");
    if (pattern) {
      const scale = Math.max(0.45, zoom * 0.85);
      octx.save();
      if (typeof DOMMatrix !== "undefined" && typeof pattern.setTransform === "function") {
        try {
          pattern.setTransform(new DOMMatrix().scale(scale, scale * 0.72));
        } catch {
          // Draw pattern untransformed when DOMMatrix.scale is unavailable or throws.
        }
      }
      octx.globalAlpha = biomeGroundImg ? 0.94 : 0.45;
      octx.fillStyle = pattern;
      octx.fillRect(0, 0, cacheW, cacheH);
      octx.restore();
    }
  }

  // Macro tonal variation patches (4-8 tile warm sunlit crests & cool dark troughs)
  if (typeof octx.createRadialGradient === "function") {
    const patchStep = 5;
    for (let gy = 0; gy < h; gy += patchStep) {
      for (let gx = 0; gx < w; gx += patchStep) {
        if (!isWalkableFloor(getTileAtGrid(gx, gy))) continue;
        const jx = gx + hashFloat(gx, gy, seed + 5) * patchStep;
        const jy = gy + hashFloat(gx, gy, seed + 13) * patchStep;
        const center = localPoint(terrain.originX + jx, terrain.originY + jy);
        const radius = (3.4 + hashFloat(gx, gy, seed + 29) * 4.2) * halfW;
        const isWarm = hashFloat(gx, gy, seed + 41) > 0.46;
        octx.save();
        octx.translate(center.x, center.y);
        octx.scale(1, 0.56);
        const mg = octx.createRadialGradient(0, 0, radius * 0.1, 0, 0, radius);
        mg.addColorStop(0, isWarm ? profile.tokens.keyLight : profile.tokens.coolFill);
        mg.addColorStop(1, "rgba(0,0,0,0)");
        octx.globalAlpha = isWarm ? 0.65 : 0.48;
        octx.fillStyle = mg;
        octx.beginPath();
        octx.arc(0, 0, radius, 0, Math.PI * 2);
        octx.fill();
        octx.restore();
      }
    }
  }

  // Soft feathered overlays for Road (7), SanctumFloor (8), ShallowWater (9), Bridge (4)
  for (let gy = 0; gy < h; gy++) {
    const v = terrain.originY + gy;
    for (let gx = 0; gx < w; gx++) {
      const t = tiles[gy * w + gx];
      if (t !== 7 && t !== 8 && t !== 9 && t !== 4) continue;
      const u = terrain.originX + gx;
      const c = localPoint(u + 0.5, v + 0.5);
      if (t === 4) {
        const p0 = localPoint(u, v);
        const p1 = localPoint(u + 1, v);
        const p2 = localPoint(u + 1, v + 1);
        const p3 = localPoint(u, v + 1);
        drawDiamond(octx, p0, p1, p2, p3, theme.tileBridge, undefined);
        if (bridgeImg) {
          octx.save();
          octx.beginPath();
          traceDiamond(octx, p0, p1, p2, p3);
          octx.clip();
          octx.globalAlpha = 0.62;
          octx.drawImage(bridgeImg, p3.x, p0.y, halfW * 2, halfH * 2);
          octx.restore();
        }
        continue;
      }

      if (typeof octx.createRadialGradient === "function") {
        const blendR = halfW * 1.38;
        const tint = t === 7 ? profile.tokens.roadBlend : t === 8 ? profile.tokens.sanctumBlend : profile.tokens.shallowWaterEdge;
        octx.save();
        octx.translate(c.x, c.y);
        octx.scale(1, pitch * 1.08);
        const sg = octx.createRadialGradient(0, 0, blendR * 0.16, 0, 0, blendR);
        sg.addColorStop(0, tint);
        sg.addColorStop(1, "rgba(0,0,0,0)");
        octx.fillStyle = sg;
        octx.beginPath();
        octx.arc(0, 0, blendR, 0, Math.PI * 2);
        octx.fill();
        octx.restore();
      }
    }
  }
  octx.restore();

  // Deep water (3) & boss door (5) tiles
  for (let gy = 0; gy < h; gy++) {
    const v = terrain.originY + gy;
    for (let gx = 0; gx < w; gx++) {
      const t = tiles[gy * w + gx];
      if (t !== 3 && t !== 5) continue;
      const u = terrain.originX + gx;
      const p0 = localPoint(u, v);
      const p1 = localPoint(u + 1, v);
      const p2 = localPoint(u + 1, v + 1);
      const p3 = localPoint(u, v + 1);
      const fill = t === 3 ? theme.tileWater : isBossDoorLocked ? theme.tileBossLocked : theme.tileBossOpen;
      const tex = t === 3 ? (waterImg ?? floorImg) : (bossDoorImg ?? wallImg);
      drawDiamond(octx, p0, p1, p2, p3, fill, undefined);
      if (tex) {
        octx.save();
        octx.beginPath();
        traceDiamond(octx, p0, p1, p2, p3);
        octx.clip();
        octx.globalAlpha = t === 5 ? 0.68 : 0.45;
        octx.drawImage(tex, p3.x, p0.y, halfW * 2, halfH * 2);
        octx.restore();
      }
    }
  }

  // --- PASS 3: Baked high-density static micro-decals (220-340 per map, 0ms/frame!) ---
  const families: DecorFamily[] = [profile.primaryDecor, profile.primaryDecor, profile.secondaryDecor, profile.tertiaryDecor];
  const excluded: Vec2Dto[] = [terrain.activeCheckpoint];
  if (terrain.exitPortalPosition) excluded.push(terrain.exitPortalPosition);
  const targetDecals = Math.min(340, Math.max(220, Math.floor((w * h) * 0.14)));
  for (let i = 0; i < targetDecals; i++) {
    const gx = Math.floor(hashFloat(i, 1, seed + 101) * w);
    const gy = Math.floor(hashFloat(i, 2, seed + 103) * h);
    if (getTileAtGrid(gx, gy) !== 1) continue;
    const wx = terrain.originX + gx + 0.18 + hashFloat(i, 3, seed + 107) * 0.64;
    const wy = terrain.originY + gy + 0.18 + hashFloat(i, 4, seed + 109) * 0.64;
    if (excluded.some((p) => Math.hypot(wx - p.x, wy - p.y) < 2.2)) continue;
    const fam = families[Math.floor(hashFloat(i, 5, seed + 113) * families.length)];
    const variant = Math.floor(hashFloat(i, 6, seed + 127) * 4);
    const img = decorImgs[fam]?.[variant] ?? null;
    if (!img) continue;
    const sp = localPoint(wx, wy);
    const size = (15 + hashFloat(i, 7, seed + 131) * 11) * zoom;
    const flip = hashFloat(i, 8, seed + 137) > 0.5 ? -1 : 1;
    octx.save();
    octx.translate(sp.x, sp.y);
    octx.scale(flip, 1);
    octx.globalAlpha = 0.52 + hashFloat(i, 9, seed + 139) * 0.28;
    octx.drawImage(img, -size * 0.5, -size * 0.68, size, size);
    octx.restore();
  }

  // --- PASS 4: Baked 256×256 Multi-Tile Landmarks (MapSceneStamp) ---
  for (const scene of terrain.scenes ?? []) {
    const sp = localPoint(scene.center.x, scene.center.y);
    const landmarkImg = landmarkImgs.get(scene.sceneKind) ?? null;
    const drawSize = Math.max(118, Math.min(256, scene.radiusMeters * halfW * 1.15)) * Math.max(0.85, zoom * 0.95);
    drawGroundSkirt(octx, sp.x, sp.y, drawSize * 0.58, drawSize * 0.29, biomeKey, 0.78);
    if (showShadows) {
      drawDirectionalShadow(octx, sp.x, sp.y + drawSize * 0.06, drawSize * 0.36, drawSize * 0.16, drawSize * 0.42, biomeKey, zoom, 0.72);
    }
    if (landmarkImg) {
      octx.save();
      octx.globalAlpha = 0.96;
      octx.drawImage(landmarkImg, sp.x - drawSize * 0.5, sp.y - drawSize * 0.74, drawSize, drawSize);
      octx.restore();
    }
  }

  // --- PASS 5: Extruded walls + directional cliff shadows + organic cliff rock stamps ---
  const loadedCliffs = cliffImgs.filter((img): img is HTMLImageElement => img !== null);
  for (let gy = 0; gy < h; gy++) {
    const v = terrain.originY + gy;
    for (let gx = 0; gx < w; gx++) {
      const t = tiles[gy * w + gx];
      if (isWalkableFloor(t)) {
        // Soft directional wall shadow onto adjacent floor tile
        if (showShadows) {
          const p0 = localPoint(terrain.originX + gx, v);
          const p1 = localPoint(terrain.originX + gx + 1, v);
          const p3 = localPoint(terrain.originX + gx, v + 1);
          const northWall = isWallTile(getTileAtGrid(gx, gy - 1));
          const westWall = isWallTile(getTileAtGrid(gx - 1, gy));
          if (northWall || westWall) {
            octx.save();
            octx.strokeStyle = theme.wallAoShadow;
            octx.globalAlpha = 0.5;
            octx.lineWidth = Math.max(2, zoom * 4.5);
            if (northWall) {
              octx.beginPath();
              octx.moveTo(p0.x, p0.y);
              octx.lineTo(p1.x, p1.y);
              octx.stroke();
            }
            if (westWall) {
              octx.beginPath();
              octx.moveTo(p0.x, p0.y);
              octx.lineTo(p3.x, p3.y);
              octx.stroke();
            }
            octx.restore();
          }
        }
        continue;
      }

      if (!isWallTile(t)) continue;
      const u = terrain.originX + gx;
      const p0 = localPoint(u, v);
      const p1 = localPoint(u + 1, v);
      const p2 = localPoint(u + 1, v + 1);
      const p3 = localPoint(u, v + 1);
      drawWallExtrusion(octx, t, p0, p1, p2, p3, halfW, halfH, zoom, showShadows, pal, wallImg, secretWallImg);

      // Stamp organic cliff-rock outcrops along edges bordering Floor or Void to break diamond symmetry
      if (loadedCliffs.length > 0 && t === 2) {
        const edgeFloor =
          isWalkableFloor(getTileAtGrid(gx + 1, gy)) ||
          isWalkableFloor(getTileAtGrid(gx - 1, gy)) ||
          isWalkableFloor(getTileAtGrid(gx, gy + 1)) ||
          isWalkableFloor(getTileAtGrid(gx, gy - 1));
        const edgeVoid =
          getTileAtGrid(gx + 1, gy) === 0 ||
          getTileAtGrid(gx - 1, gy) === 0 ||
          getTileAtGrid(gx, gy + 1) === 0 ||
          getTileAtGrid(gx, gy - 1) === 0;
        if ((edgeFloor || edgeVoid) && hashFloat(gx, gy, seed + 211) < (edgeVoid ? 0.68 : 0.44)) {
          const cliff = loadedCliffs[Math.floor(hashFloat(gx, gy, seed + 223) * loadedCliffs.length)];
          const cPos = localPoint(u + 0.5, v + 0.5);
          const scale = 0.78 + hashFloat(gx, gy, seed + 227) * 0.48;
          const cw = halfW * 2.25 * scale;
          const ch = cw;
          const flip = hashFloat(gx, gy, seed + 229) > 0.5 ? -1 : 1;
          const jx = (hashFloat(gx, gy, seed + 233) - 0.5) * halfW * 0.45;
          const jy = (hashFloat(gx, gy, seed + 239) - 0.5) * halfH * 0.35;
          octx.save();
          octx.translate(cPos.x + jx, cPos.y + jy - 8 * zoom);
          octx.scale(flip, 1);
          octx.globalAlpha = 0.9;
          octx.drawImage(cliff, -cw * 0.5, -ch * 0.66, cw, ch);
          octx.restore();
        }
      }
    }
  }

  // --- PASS 6: Subtle foreground mist wisps hugging outer void cliffs ---
  if (typeof octx.createRadialGradient === "function") {
    const wispR = profile.voidMistRadiusTiles * halfW * 0.52;
    for (let gy = 0; gy < h; gy += 2) {
      for (let gx = 0; gx < w; gx += 2) {
        if (!isWallTile(getTileAtGrid(gx, gy))) continue;
        const facesVoid =
          getTileAtGrid(gx + 1, gy) === 0 || getTileAtGrid(gx, gy + 1) === 0;
        if (!facesVoid || hashFloat(gx, gy, seed + 307) > 0.42) continue;
        const c = localPoint(terrain.originX + gx + 0.5, terrain.originY + gy + 0.5);
        octx.save();
        octx.translate(c.x, c.y + halfH * 0.35);
        octx.scale(1, 0.46);
        const fg = octx.createRadialGradient(0, 0, wispR * 0.08, 0, 0, wispR);
        fg.addColorStop(0, profile.tokens.voidMistMid);
        fg.addColorStop(1, "rgba(0,0,0,0)");
        octx.globalAlpha = profile.voidMistDensity * 0.42;
        octx.fillStyle = fg;
        octx.beginPath();
        octx.arc(0, 0, wispR, 0, Math.PI * 2);
        octx.fill();
        octx.restore();
      }
    }
  }

  terrainCache = { canvas, key, offsetX, offsetY, bakeZoom: zoom };
  return terrainCache;
}

export function renderTerrainLayer(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  elapsed: number,
  terrain: MapTerrainSnapshot,
  tick: WorldTickSnapshot,
  state: RenderState,
  settings: GameSettings,
  cam: Vec2Dto,
  halfW: number,
  halfH: number,
  pal: Palette,
  tilesetKey: string,
  npcs: readonly NpcDto[],
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto
): void {
  const theme = getCanvasTheme();
  const zoom = state.smoothZoom ?? settings.cameraZoom;
  const pitch = settings.isoPitch;
  const biomeKey = resolveBiomeProfile(terrain.areaId, tilesetKey);
  const profile = BIOME_VISUAL_PROFILES[biomeKey];

  const fallbackArea =
    tilesetKey === "crypt" ? "AR02" : tilesetKey === "keep" ? "AR03" : tilesetKey === "hub" ? "AR04" : "AR01";
  const biomeGroundImg = getBiomeGroundImage(biomeKey);
  const floorImg = getTilesetImage(terrain.areaId) ?? getTilesetImage(fallbackArea);
  const floorAltImg = getTilesetImage(
    tilesetKey === "crypt" ? "TILE_FLOOR_ALT_CRYPT" : tilesetKey === "keep" || tilesetKey === "hub" ? "TILE_FLOOR_ALT_KEEP" : "TILE_FLOOR_ALT_FIELDS"
  );
  const wallImg = getTilesetImage(
    tilesetKey === "crypt" || tilesetKey === "keep" || tilesetKey === "hub" ? "TILE_WALL_BRICK" : "TILE_WALL_STONE"
  );
  const secretWallImg = getTilesetImage("TILE_SECRET_WALL");
  const bossDoorImg = getTilesetImage("TILE_BOSS_DOOR");
  const shrineTileImg = getTilesetImage("TILE_SHRINE");
  const waterImg = getTilesetImage("TILE_WATER");
  const bridgeImg = getTilesetImage("TILE_BRIDGE");

  for (let v = 0; v < 3; v++) {
    cliffImgBuffer[v] = getBiomeCliffImage(biomeKey, v);
  }
  for (let f = 0; f < DECOR_FAMILIES.length; f++) {
    const fam = DECOR_FAMILIES[f];
    const row = decorImgBuffers[fam];
    for (let v = 0; v < 4; v++) {
      row[v] = getDecorImage(fam, v);
    }
  }
  for (let k = 0; k < LANDMARK_SCENE_KINDS.length; k++) {
    const kind = LANDMARK_SCENE_KINDS[k];
    landmarkImgMap.set(kind, getLandmarkImage(kind));
  }

  // Bake terrain at a single stable zoom that fits MAX_OFFSCREEN_DIM, then scale smoothly on blit.
  // Eliminates 54MB map rebakes during wheel zoom and removes the >1.21x zoom fallback cliff.
  const spanTiles = terrain.width + terrain.height;
  const unitMistPad = profile.voidMistRadiusTiles * ISO_HALF_W * 0.75 + 24;
  const unitW = spanTiles * ISO_HALF_W + unitMistPad * 2;
  const unitH = spanTiles * ISO_HALF_W * pitch + 52 + unitMistPad * 2;
  const maxFitZoom = Math.min(
    (MAX_OFFSCREEN_DIM - 16) / Math.max(1, unitW),
    (MAX_OFFSCREEN_DIM - 16) / Math.max(1, unitH)
  );
  const bakeZoom = Math.max(0.5, Math.min(1.15, Math.floor(maxFitZoom * 20) / 20));
  const bakeHalfW = ISO_HALF_W * bakeZoom;
  const bakeHalfH = bakeHalfW * pitch;

  const cache = getOrBuildTerrainCache(
    terrain,
    state.decodedTiles,
    bakeHalfW,
    bakeHalfH,
    bakeZoom,
    pitch,
    settings.showShadows,
    tick.isBossDoorLocked,
    biomeKey,
    tilesetKey,
    pal,
    biomeGroundImg,
    floorImg,
    floorAltImg,
    wallImg,
    secretWallImg,
    bossDoorImg,
    waterImg,
    bridgeImg,
    cliffImgBuffer,
    decorImgBuffers,
    landmarkImgMap
  );

  if (cache) {
    const originScreen = w2s({ x: terrain.originX, y: terrain.originY }, cam);
    const scale = zoom / cache.bakeZoom;
    if (Math.abs(scale - 1) < 0.0005) {
      ctx.drawImage(cache.canvas, originScreen.x - cache.offsetX, originScreen.y - cache.offsetY);
    } else {
      ctx.drawImage(
        cache.canvas,
        originScreen.x - cache.offsetX * scale,
        originScreen.y - cache.offsetY * scale,
        cache.canvas.width * scale,
        cache.canvas.height * scale
      );
    }
  } else {
    const span = Math.ceil(Math.max(width / Math.max(1, halfW * 2), height / Math.max(1, halfH * 2)) + 6);
    const minU = Math.floor(cam.x) - span;
    const maxU = minU + span * 2;
    const minV = Math.floor(cam.y) - span;
    const maxV = minV + span * 2;

    for (let u = minU; u <= maxU; u++) {
      for (let v = minV; v <= maxV; v++) {
        const t = tileAt(terrain, state.decodedTiles, u + 0.5, v + 0.5);
        if (t === 0) continue;

        const p0 = w2s({ x: u, y: v }, cam);
        const p1 = w2s({ x: u + 1, y: v }, cam);
        const p2 = w2s({ x: u + 1, y: v + 1 }, cam);
        const p3 = w2s({ x: u, y: v + 1 }, cam);
        if (p2.x < -halfW * 2 || p0.x > width + halfW * 2 || p2.y < -halfH * 2 || p0.y > height + halfH * 2) continue;

        drawFallbackSingleTile(
          ctx,
          t,
          u,
          v,
          terrain.areaSeed,
          p0,
          p1,
          p2,
          p3,
          halfW,
          halfH,
          zoom,
          settings.showShadows,
          tick.isBossDoorLocked,
          pal,
          biomeGroundImg,
          floorImg,
          floorAltImg,
          wallImg,
          secretWallImg,
          bossDoorImg,
          waterImg,
          bridgeImg
        );
      }
    }
  }

  // Animated mystical shimmer on special landmarks (live frame, very cheap)
  for (const scene of terrain.scenes ?? []) {
    const kind = scene.sceneKind;
    const isMystical = /ChoirRitualCircle|ChasmAltar|FrozenRift|BlightGrove/.test(kind);
    if (!isMystical) continue;
    const sp = w2s(scene.center, cam);
    const r = scene.radiusMeters * halfW;
    if (sp.x + r < 0 || sp.x - r > width || sp.y + r * 0.5 < 0 || sp.y - r * 0.5 > height) continue;
    if (typeof ctx.createRadialGradient === "function") {
      const pulse = 0.72 + Math.sin(elapsed * 2.0 + scene.center.x * 0.5) * 0.28;
      ctx.save();
      ctx.translate(sp.x, sp.y);
      ctx.scale(1, 0.52);
      const rg = ctx.createRadialGradient(0, 0, r * 0.08, 0, 0, r * 0.78 * pulse);
      rg.addColorStop(0, profile.tokens.runePulse);
      rg.addColorStop(1, "rgba(0,0,0,0)");
      ctx.globalAlpha = 0.55;
      ctx.fillStyle = rg;
      ctx.beginPath();
      ctx.arc(0, 0, r * 0.78 * pulse, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }
  }

  // Subtle warm sanctuary lamplight pools in Town hubs (AR04, AR15, AR16)
  if (terrain.isTown || tilesetKey === "hub" || ["AR04", "AR15", "AR16"].includes(terrain.areaId)) {
    const lightPoints: Vec2Dto[] = [
      ...tick.interactives.filter((o) => !o.isActivated).map((o) => o.position),
      ...npcs.map((n) => ({ x: n.worldX, y: n.worldY })),
    ];
    for (const lp of lightPoints) {
      const sp = w2s(lp, cam);
      const r = 72 * zoom;
      const pulse = 0.92 + Math.sin(elapsed * 2.2 + lp.x) * 0.08;
      const grad = ctx.createRadialGradient(sp.x, sp.y, 4 * zoom, sp.x, sp.y, r * pulse);
      grad.addColorStop(0, profile.tokens.keyLight);
      grad.addColorStop(1, profile.tokens.keyLightEdge);
      ctx.fillStyle = grad;
      ctx.beginPath();
      ctx.arc(sp.x, sp.y, r * pulse, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // Hover tile reticle
  if (state.hoverWorld) {
    const hu = Math.floor(state.hoverWorld.x);
    const hv = Math.floor(state.hoverWorld.y);
    const p0 = w2s({ x: hu, y: hv }, cam);
    const p1 = w2s({ x: hu + 1, y: hv }, cam);
    const p2 = w2s({ x: hu + 1, y: hv + 1 }, cam);
    const p3 = w2s({ x: hu, y: hv + 1 }, cam);
    drawDiamond(ctx, p0, p1, p2, p3, "rgba(200,162,79,0.12)", "rgba(232,195,106,0.6)");
  }

  // Move target marker
  if (tick.player.moveTarget) {
    const mt = w2s(tick.player.moveTarget, cam);
    ctx.beginPath();
    ctx.arc(mt.x, mt.y, 7 + Math.sin(elapsed * 8) * 2, 0, Math.PI * 2);
    ctx.strokeStyle = "rgba(46,176,138,0.85)";
    ctx.lineWidth = 1.5;
    ctx.stroke();
  }

  // Checkpoint beacon
  const cp = w2s(terrain.activeCheckpoint, cam);
  ctx.beginPath();
  ctx.arc(cp.x, cp.y, 13 * zoom, 0, Math.PI * 2);
  ctx.fillStyle = "rgba(243,223,150,0.22)";
  ctx.fill();
  ctx.strokeStyle = theme.interactableGold;
  ctx.lineWidth = 2;
  ctx.stroke();
  const waypointImg = getPropImage("PROP_WAYPOINT");
  if (waypointImg) ctx.drawImage(waypointImg, cp.x - 23 * zoom, cp.y - 23 * zoom, 46 * zoom, 46 * zoom);
  ctx.fillStyle = theme.interactableGold;
  ctx.font = CANVAS_FONTS.display(11, 600);
  ctx.textAlign = "center";
  ctx.fillText("Waypoint", cp.x, cp.y - (waypointImg ? 29 : 17) * zoom);

  // Exit portal
  state.exitPortalHitbox = null;
  if (terrain.exitPortalPosition) {
    const ex = w2s(terrain.exitPortalPosition, cam);
    const col = tick.isExitUnlocked ? theme.interactableGold : theme.telegraphDanger;
    const hitRect = { x: ex.x - 32 * zoom, y: ex.y - 42 * zoom, w: 64 * zoom, h: 68 * zoom };
    state.exitPortalHitbox = hitRect;
    const hovered = hitTestRect(state.pointerScreen, hitRect);
    ctx.beginPath();
    ctx.arc(ex.x, ex.y, (hovered ? 24 : 20) * zoom, 0, Math.PI * 2);
    ctx.fillStyle = tick.isExitUnlocked ? "rgba(243,223,150,0.24)" : "rgba(217,74,42,0.24)";
    ctx.fill();
    ctx.strokeStyle = col;
    ctx.lineWidth = hovered ? 3 : 2.5;
    ctx.stroke();
    const portalImg = getPropImage(tick.isExitUnlocked ? "PROP_PORTAL_OPEN" : "PROP_PORTAL_LOCKED");
    if (portalImg) ctx.drawImage(portalImg, ex.x - 27 * zoom, ex.y - 34 * zoom, 54 * zoom, 54 * zoom);
    ctx.fillStyle = hovered ? theme.textHighlight : col;
    ctx.font = CANVAS_FONTS.display(13, 600);
    ctx.textAlign = "center";
    const label = terrain.nextExitAreaId
      ? tick.isExitUnlocked ? `Exit -> ${terrain.nextExitAreaId}` : `Exit -> ${terrain.nextExitAreaId} [LOCKED]`
      : "Exit Portal";
    ctx.fillText(label, ex.x, ex.y - (portalImg ? 40 : 26) * zoom);
  }

  // Interactive world objects
  state.interactiveHitboxes = [];
  for (const obj of tick.interactives) {
    if (obj.isActivated) continue;
    const pos = w2s(obj.position, cam);
    const propId = resolveInteractivePropId(obj.id, obj.kind, obj.displayName);
    const col = /ambush|beacon/i.test(`${obj.id} ${obj.kind}`) ? theme.ambushBeacon : obj.isCorruptedShrine ? theme.dotViolet
      : propId === "PROP_FLAME_VEIN" ? theme.flameCrystal
        : propId === "PROP_WELLSPRING" ? theme.beneficialTeal
          : theme.interactableGold;
    const box = {
      x: pos.x - 24 * zoom,
      y: pos.y - 32 * zoom,
      w: 48 * zoom,
      h: 52 * zoom,
      id: obj.id,
      kind: obj.kind,
      displayName: obj.displayName,
    };
    state.interactiveHitboxes.push(box);
    const isHovered = hitTestRect(state.pointerScreen, box);

    if (shrineTileImg && (obj.kind === "DevotionShrine" || obj.isCorruptedShrine)) {
      ctx.save();
      ctx.globalAlpha = 0.72;
      ctx.drawImage(shrineTileImg, pos.x - 28 * zoom, pos.y - 16 * zoom, 56 * zoom, 32 * zoom);
      ctx.restore();
    }

    const objImg = getPropImage(propId);
    if (objImg) {
      if (isHovered) {
        ctx.beginPath();
        ctx.arc(pos.x, pos.y, 24 * zoom, 0, Math.PI * 2);
        ctx.fillStyle = "rgba(243,223,150,0.18)";
        ctx.fill();
        ctx.strokeStyle = col;
        ctx.lineWidth = 2;
        ctx.stroke();
      }
      ctx.drawImage(objImg, pos.x - 21 * zoom, pos.y - 26 * zoom, 42 * zoom, 42 * zoom);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, (isHovered ? 15 : 12) * zoom, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(23,20,17,0.75)";
      ctx.fill();
      ctx.strokeStyle = col;
      ctx.lineWidth = isHovered ? 2.5 : 2;
      ctx.stroke();
    }

    ctx.font = isHovered ? CANVAS_FONTS.ui(11, 700) : CANVAS_FONTS.ui(11, 600);
    ctx.fillStyle = isHovered ? theme.textHighlight : col;
    ctx.textAlign = "center";
    ctx.fillText(obj.displayName, pos.x, pos.y - (objImg ? 31 : 17) * zoom);
  }
}
