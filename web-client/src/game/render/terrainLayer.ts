import type { MapTerrainSnapshot, Vec2Dto, WorldTickSnapshot } from "../../api/types";
import { getPropImage, getTilesetImage } from "../assetLoader";
import type { GameSettings } from "../gameSettings";
import { drawDiamond, tileAt, type RenderState } from "./isoMath";
import { getCanvasTheme } from "./themeTokens";

export interface Palette {
  floor: string;
  floorAlt: string;
  wall: string;
  accent: string;
  mote: string;
  bg: string;
}

export const PALETTES: Record<string, Palette> = {
  fields: { bg: "#141210", floor: "#252321", floorAlt: "#201e1c", wall: "#3d3630", accent: "#d95c29", mote: "rgba(173,158,143,0.38)" },
  crypt: { bg: "#0c0f16", floor: "#151a25", floorAlt: "#111620", wall: "#263040", accent: "#2e8557", mote: "rgba(71,158,112,0.36)" },
  keep: { bg: "#181a1f", floor: "#2a2c32", floorAlt: "#24262b", wall: "#47454a", accent: "#38a3b8", mote: "rgba(191,61,56,0.40)" },
  hub: { bg: "#1e1912", floor: "#382f23", floorAlt: "#31281e", wall: "#574733", accent: "#f0c252", mote: "rgba(250,209,107,0.38)" },
  caldera: { bg: "#17100e", floor: "#281d1a", floorAlt: "#221815", wall: "#422e26", accent: "#f57a2e", mote: "rgba(250,166,64,0.42)" },
};

const MAX_OFFSCREEN_DIM = 4096;

interface TerrainCache {
  canvas: HTMLCanvasElement;
  key: string;
  offsetX: number;
  offsetY: number;
}

let terrainCache: TerrainCache | null = null;

function drawSingleTile(
  ctx: CanvasRenderingContext2D,
  t: number,
  u: number,
  v: number,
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
  wallImg: HTMLImageElement | null,
  waterImg: HTMLImageElement | null,
  bridgeImg: HTMLImageElement | null
): void {
  let fill = (u + v) % 2 === 0 ? pal.floorAlt : pal.floor;
  let tex: HTMLImageElement | null = floorImg;
  if (t === 2 || t === 6) {
    fill = pal.wall;
    tex = wallImg;
  } else if (t === 3) {
    fill = "#12212b";
    tex = waterImg ?? floorImg;
  } else if (t === 4) {
    fill = "#6e5628";
    tex = bridgeImg ?? floorImg;
  } else if (t === 5) {
    fill = isBossDoorLocked ? "#6e251c" : "#1f5e4b";
    tex = wallImg;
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
    ctx.globalAlpha = t === 2 || t === 6 ? 0.5 : 0.36;
    ctx.drawImage(tex, p3.x, p0.y, halfW * 2, halfH * 2);
    ctx.restore();
  }

  if (showShadows && (t === 2 || t === 6)) {
    const capH = 14 * zoom;
    ctx.beginPath();
    ctx.moveTo(p0.x, p0.y - capH);
    ctx.lineTo(p1.x, p1.y - capH);
    ctx.lineTo(p2.x, p2.y - capH);
    ctx.lineTo(p3.x, p3.y - capH);
    ctx.closePath();
    ctx.fillStyle = t === 6 ? "rgba(200,162,79,0.26)" : "rgba(255,255,255,0.06)";
    ctx.fill();
    ctx.strokeStyle = t === 6 ? "rgba(200,162,79,0.55)" : "rgba(0,0,0,0.35)";
    ctx.stroke();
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
  wallImg: HTMLImageElement | null,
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
    terrain.areaSeed,
    zoom,
    pitch,
    showShadows ? 1 : 0,
    isBossDoorLocked ? 1 : 0,
    tilesetKey,
    floorImg ? 1 : 0,
    wallImg ? 1 : 0,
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
        wallImg,
        waterImg,
        bridgeImg
      );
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
  w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto
): void {
  const theme = getCanvasTheme();
  const zoom = settings.cameraZoom;
  const pitch = settings.isoPitch;

  const floorImg = getTilesetImage(terrain.areaId) ?? getTilesetImage(
    tilesetKey === "crypt" ? "AR02" : tilesetKey === "keep" ? "AR03" : tilesetKey === "hub" ? "AR04" : "AR01"
  );
  const wallImg = getTilesetImage(
    tilesetKey === "crypt" || tilesetKey === "keep" || tilesetKey === "hub" ? "TILE_WALL_BRICK" : "TILE_WALL_STONE"
  );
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
    wallImg,
    waterImg,
    bridgeImg
  );

  if (cache) {
    const originScreen = w2s({ x: terrain.originX, y: terrain.originY }, cam);
    ctx.drawImage(cache.canvas, originScreen.x - cache.offsetX, originScreen.y - cache.offsetY);
  } else {
    const span = Math.ceil(19 / Math.max(0.7, zoom));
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
          wallImg,
          waterImg,
          bridgeImg
        );
      }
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
  if (terrain.exitPortalPosition) {
    const ex = w2s(terrain.exitPortalPosition, cam);
    const col = tick.isExitUnlocked ? theme.interactableGold : theme.telegraphDanger;
    ctx.beginPath();
    ctx.arc(ex.x, ex.y, 20 * zoom, 0, Math.PI * 2);
    ctx.fillStyle = tick.isExitUnlocked ? "rgba(243,223,150,0.24)" : "rgba(217,74,42,0.24)";
    ctx.fill();
    ctx.strokeStyle = col;
    ctx.lineWidth = 2.5;
    ctx.stroke();
    const portalImg = getPropImage(tick.isExitUnlocked ? "PROP_PORTAL_OPEN" : "PROP_PORTAL_LOCKED");
    if (portalImg) ctx.drawImage(portalImg, ex.x - 27 * zoom, ex.y - 34 * zoom, 54 * zoom, 54 * zoom);
    ctx.fillStyle = col;
    ctx.font = "600 12px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    const label = terrain.nextExitAreaId
      ? tick.isExitUnlocked ? `Exit -> ${terrain.nextExitAreaId}` : `Exit -> ${terrain.nextExitAreaId} [LOCKED]`
      : "Exit Portal";
    ctx.fillText(label, ex.x, ex.y - (portalImg ? 40 : 26) * zoom);
  }

  // Interactives (Shrines, Troves, Hub Stations, Supply Cache)
  for (const obj of tick.interactives) {
    if (obj.isActivated) continue;
    const pos = w2s(obj.position, cam);
    const col = obj.isCorruptedShrine ? theme.dotViolet : obj.kind === "Wellspring" ? theme.resEs : theme.interactableGold;
    const propId = obj.kind === "Wellspring"
      ? "PROP_WELLSPRING"
      : obj.kind === "DevotionShrine" || obj.isCorruptedShrine
        ? "PROP_SHRINE"
        : /waygate|obelisk|waypoint/i.test(`${obj.kind} ${obj.displayName}`)
          ? "PROP_WAYPOINT"
          : "PROP_TREASURE";
    const objImg = getPropImage(propId);
    if (objImg) {
      ctx.drawImage(objImg, pos.x - 20 * zoom, pos.y - 24 * zoom, 40 * zoom, 40 * zoom);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, 12 * zoom, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(23,20,17,0.75)";
      ctx.fill();
      ctx.strokeStyle = col;
      ctx.lineWidth = 2;
      ctx.stroke();
    }
    ctx.font = "600 11px Segoe UI, sans-serif";
    ctx.fillStyle = col;
    ctx.textAlign = "center";
    ctx.fillText(obj.displayName, pos.x, pos.y - (objImg ? 29 : 17) * zoom);
  }
}
