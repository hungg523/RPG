import type { MapTerrainSnapshot, NpcDto, Vec2Dto, WorldTickSnapshot } from "../../api/types";
import { getPropImage, getTilesetImage } from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import { drawDiamond, hitTestRect, tileAt, type RenderState } from "./isoMath";
import { BIOME_PALETTES, getCanvasTheme, type BiomePalette } from "./themeTokens";

export type Palette = BiomePalette;
export const PALETTES: Record<string, BiomePalette> = BIOME_PALETTES;

const MAX_OFFSCREEN_DIM = 4096;

interface TerrainCache {
  canvas: HTMLCanvasElement;
  key: string;
  offsetX: number;
  offsetY: number;
}

let terrainCache: TerrainCache | null = null;

function hashCell(u: number, v: number, seed: number): number {
  let h = (u * 374761393 + v * 668265263 + seed * 1442695041) | 0;
  h = ((h ^ (h >>> 13)) * 1274126177) | 0;
  return ((h ^ (h >>> 16)) >>> 0) % 100;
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

function drawSingleTile(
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
  floorImg: HTMLImageElement | null,
  floorAltImg: HTMLImageElement | null,
  wallImg: HTMLImageElement | null,
  secretWallImg: HTMLImageElement | null,
  bossDoorImg: HTMLImageElement | null,
  waterImg: HTMLImageElement | null,
  bridgeImg: HTMLImageElement | null
): void {
  const theme = getCanvasTheme();
  const cellHash = hashCell(u, v, seed);
  let fill = (u + v) % 2 === 0 ? pal.floorAlt : pal.floor;
  let tex: HTMLImageElement | null = cellHash < 22 && floorAltImg ? floorAltImg : floorImg;
  if (t === 2) {
    fill = pal.wall;
    tex = wallImg;
  } else if (t === 6) {
    fill = pal.wall;
    tex = secretWallImg ?? wallImg;
  } else if (t === 3) {
    fill = theme.tileWater;
    tex = waterImg ?? floorImg;
  } else if (t === 4) {
    fill = theme.tileBridge;
    tex = bridgeImg ?? floorImg;
  } else if (t === 5) {
    fill = isBossDoorLocked ? theme.tileBossLocked : theme.tileBossOpen;
    tex = bossDoorImg ?? wallImg;
  } else if (t === 7) { fill=theme.tileRoad; tex=floorImg;
  } else if (t === 8) { fill=theme.tileSanctum; tex=floorAltImg ?? floorImg;
  } else if (t === 9) { fill=theme.tileShallowWater; tex=waterImg ?? floorImg;
  }

  drawDiamond(ctx, p0, p1, p2, p3, fill, "rgba(0,0,0,0.22)");

  if (tex) {
    ctx.save();
    ctx.beginPath();
    ctx.moveTo(p0.x, p0.y);
    ctx.lineTo(p1.x, p1.y);
    ctx.lineTo(p2.x, p2.y);
    ctx.lineTo(p3.x, p3.y);
    ctx.closePath();
    ctx.clip();
    ctx.globalAlpha = t === 2 || t === 6 || t === 5 ? 0.56 : 0.38;
    ctx.drawImage(tex, p3.x, p0.y, halfW * 2, halfH * 2);
    ctx.restore();
  }

  if (showShadows && (t === 2 || t === 6)) {
    const capH = 18 * zoom;
    ctx.fillStyle=theme.wallFaceLeft;ctx.beginPath();ctx.moveTo(p3.x,p3.y);ctx.lineTo(p2.x,p2.y);ctx.lineTo(p2.x,p2.y-capH);ctx.lineTo(p3.x,p3.y-capH);ctx.closePath();ctx.fill();
    ctx.fillStyle=theme.wallFaceRight;ctx.beginPath();ctx.moveTo(p2.x,p2.y);ctx.lineTo(p1.x,p1.y);ctx.lineTo(p1.x,p1.y-capH);ctx.lineTo(p2.x,p2.y-capH);ctx.closePath();ctx.fill();
    ctx.beginPath();
    ctx.moveTo(p0.x, p0.y - capH);
    ctx.lineTo(p1.x, p1.y - capH);
    ctx.lineTo(p2.x, p2.y - capH);
    ctx.lineTo(p3.x, p3.y - capH);
    ctx.closePath();
    ctx.fillStyle = t === 6 ? theme.interactableGold : fill;
    ctx.globalAlpha=t===6?.42:.95;
    ctx.fill();
    ctx.strokeStyle = theme.wallAoShadow;
    ctx.stroke();
    ctx.globalAlpha=1;
  }
  if ([1,4,7,8,9].includes(t)) {
    const mark = hashCell(u,v,seed);
    if (mark < 20) { ctx.save(); ctx.strokeStyle=theme.borderSubtle; ctx.globalAlpha=.22; ctx.lineWidth=Math.max(.5,zoom*.65); ctx.beginPath(); ctx.moveTo(p0.x+halfW*.2,p0.y+halfH*.55); ctx.lineTo(p0.x+halfW*.34,p0.y+halfH*.7); ctx.lineTo(p0.x+halfW*.3,p0.y+halfH*.86); ctx.stroke(); ctx.restore(); }
    else if (mark < 29) { ctx.save(); ctx.fillStyle=theme.beneficialTeal; ctx.globalAlpha=.2; ctx.beginPath(); ctx.arc((p0.x+p2.x)/2,(p0.y+p2.y)/2,Math.max(.6,zoom),0,Math.PI*2); ctx.fill(); ctx.restore(); }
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
  tilesetKey: string,
  pal: Palette,
  floorImg: HTMLImageElement | null,
  floorAltImg: HTMLImageElement | null,
  wallImg: HTMLImageElement | null,
  secretWallImg: HTMLImageElement | null,
  bossDoorImg: HTMLImageElement | null,
  waterImg: HTMLImageElement | null,
  bridgeImg: HTMLImageElement | null
): TerrainCache | null {
  if (typeof document === "undefined" || !tiles || terrain.width <= 0 || terrain.height <= 0) {
    return null;
  }

  const capPad = Math.ceil(16 * zoom);
  const cacheW = Math.ceil((terrain.width + terrain.height) * halfW + 4);
  const cacheH = Math.ceil((terrain.width + terrain.height) * halfH + capPad + 4);
  if (cacheW > MAX_OFFSCREEN_DIM || cacheH > MAX_OFFSCREEN_DIM) {
    return null;
  }

  const key = [
    terrain.areaId,
    terrain.areaSeed,
    zoom,
    pitch,
    showShadows ? 1 : 0,
    isBossDoorLocked ? 1 : 0,
    tilesetKey,
    floorImg ? 1 : 0,
    floorAltImg ? 1 : 0,
    wallImg ? 1 : 0,
    secretWallImg ? 1 : 0,
    bossDoorImg ? 1 : 0,
    waterImg ? 1 : 0,
    bridgeImg ? 1 : 0,
  ].join("|");

  if (terrainCache && terrainCache.key === key) {
    return terrainCache;
  }

  const canvas = terrainCache?.canvas ?? document.createElement("canvas");
  canvas.width = cacheW;
  canvas.height = cacheH;
  const octx = canvas.getContext("2d");
  if (!octx) return null;

  octx.clearRect(0, 0, cacheW, cacheH);
  const offsetX = terrain.height * halfW + 2;
  const offsetY = capPad + 2;
  const localPoint = (wx: number, wy: number): Vec2Dto => {
    const dx = wx - terrain.originX;
    const dy = wy - terrain.originY;
    return {
      x: (dx - dy) * halfW + offsetX,
      y: (dx + dy) * halfH + offsetY,
    };
  };

  for (let gy = 0; gy < terrain.height; gy++) {
    const v = terrain.originY + gy;
    for (let gx = 0; gx < terrain.width; gx++) {
      const t = tiles[gy * terrain.width + gx];
      if (t === 0) continue;
      const u = terrain.originX + gx;
      drawSingleTile(
        octx,
        t,
        u,
        v,
        terrain.areaSeed,
        localPoint(u, v),
        localPoint(u + 1, v),
        localPoint(u + 1, v + 1),
        localPoint(u, v + 1),
        halfW,
        halfH,
        zoom,
        showShadows,
        isBossDoorLocked,
        pal,
        floorImg,
        floorAltImg,
        wallImg,
        secretWallImg,
        bossDoorImg,
        waterImg,
        bridgeImg
      );
      if ([1,4,7,8,9].includes(t)) {
        const p0=localPoint(u,v), p1=localPoint(u+1,v), p3=localPoint(u,v+1);
        const north=gy>0?tiles[(gy-1)*terrain.width+gx]:0, west=gx>0?tiles[gy*terrain.width+gx-1]:0;
        octx.save(); octx.strokeStyle=getCanvasTheme().wallAoShadow; octx.globalAlpha=.48; octx.lineWidth=Math.max(1,zoom*2);
        if(north===2||north===6){octx.beginPath();octx.moveTo(p0.x,p0.y);octx.lineTo(p1.x,p1.y);octx.stroke();}
        if(west===2||west===6){octx.beginPath();octx.moveTo(p0.x,p0.y);octx.lineTo(p3.x,p3.y);octx.stroke();}
        octx.restore();
      }
    }
  }

  terrainCache = { canvas, key, offsetX, offsetY };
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
  const zoom = settings.cameraZoom;
  const pitch = settings.isoPitch;

  const fallbackArea =
    tilesetKey === "crypt" ? "AR02" : tilesetKey === "keep" ? "AR03" : tilesetKey === "hub" ? "AR04" : "AR01";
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

  const cache = getOrBuildTerrainCache(
    terrain,
    state.decodedTiles,
    halfW,
    halfH,
    zoom,
    pitch,
    settings.showShadows,
    tick.isBossDoorLocked,
    tilesetKey,
    pal,
    floorImg,
    floorAltImg,
    wallImg,
    secretWallImg,
    bossDoorImg,
    waterImg,
    bridgeImg
  );

  if (cache) {
    const originScreen = w2s({ x: terrain.originX, y: terrain.originY }, cam);
    ctx.drawImage(cache.canvas, originScreen.x - cache.offsetX, originScreen.y - cache.offsetY);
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

        drawSingleTile(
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

  for (const scene of terrain.scenes ?? []) {
    const sp = w2s(scene.center, cam);
    const r = scene.radiusMeters * halfW;
    if (sp.x + r < 0 || sp.x - r > width || sp.y + r * .5 < 0 || sp.y - r * .5 > height) continue;
    const kind = scene.sceneKind;
    const color = /ChoirRitualCircle|ChasmAltar/.test(kind) ? (/ChasmAltar/.test(kind) ? theme.chasmGlow : theme.telegraphDanger)
      : kind === "FrozenRift" ? theme.frostGlow : kind === "BlightGrove" ? theme.acidGlow
        : /WardenOutpost|AmbushCaravan/.test(kind) ? (/Ambush/.test(kind) ? theme.interactableGold : theme.borderSubtle) : null;
    if (!color) continue;
    ctx.save(); ctx.globalAlpha=.4; ctx.strokeStyle=color; ctx.lineWidth=1.5*zoom;
    ctx.setLineDash(/ChoirRitualCircle|ChasmAltar/.test(kind) ? [5*zoom,4*zoom] : []);
    ctx.beginPath(); ctx.ellipse(sp.x,sp.y,r,r*.5,0,0,Math.PI*2); ctx.stroke();
    if (/ChoirRitualCircle|ChasmAltar/.test(kind)) { ctx.setLineDash([]); ctx.beginPath(); ctx.moveTo(sp.x,sp.y-r*.22);ctx.lineTo(sp.x+r*.22,sp.y);ctx.lineTo(sp.x,sp.y+r*.22);ctx.lineTo(sp.x-r*.22,sp.y);ctx.closePath();ctx.stroke(); }
    ctx.restore();
  }

  // Subtle warm sanctuary lamplight pools in AR04 hub
  if (terrain.isTown || tilesetKey === "hub" || ["AR04", "AR15", "AR16"].includes(terrain.areaId)) {
    const lightPoints: Vec2Dto[] = [
      ...tick.interactives.filter((o) => !o.isActivated).map((o) => o.position),
      ...npcs.map((n) => ({ x: n.worldX, y: n.worldY })),
    ];
    for (const lp of lightPoints) {
      const sp = w2s(lp, cam);
      const r = 68 * zoom;
      const pulse = 0.92 + Math.sin(elapsed * 2.2 + lp.x) * 0.08;
      const grad = ctx.createRadialGradient(sp.x, sp.y, 4 * zoom, sp.x, sp.y, r * pulse);
      grad.addColorStop(0, "rgba(240,194,82,0.16)");
      grad.addColorStop(1, "rgba(240,194,82,0)");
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
  ctx.font = "600 10px Segoe UI, sans-serif";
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
    ctx.font = "600 12px Segoe UI, sans-serif";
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

    ctx.font = isHovered ? "700 11px Segoe UI, sans-serif" : "600 11px Segoe UI, sans-serif";
    ctx.fillStyle = isHovered ? theme.textHighlight : col;
    ctx.textAlign = "center";
    ctx.fillText(obj.displayName, pos.x, pos.y - (objImg ? 31 : 17) * zoom);
  }
}
