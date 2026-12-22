import type { MapTerrainSnapshot, NpcDto, Vec2Dto, WorldTickSnapshot } from "../api/types";
import { getCombatantImage, getHeroSheetImage, getHeroSpriteImage, getItemImage, getNpcSpriteImage, getPropImage, getTilesetImage } from "./assetLoader";
import { getGameSettings, type GameSettings } from "./gameSettings";
import { evaluateGroundLoot } from "./lootFilter";

export const ISO_HALF_W = 32;
export const ISO_HALF_H = 16;

interface Palette {
  floor: string;
  floorAlt: string;
  wall: string;
  accent: string;
  mote: string;
  bg: string;
}

const PALETTES: Record<string, Palette> = {
  fields: { bg: "#141210", floor: "#252321", floorAlt: "#201e1c", wall: "#3d3630", accent: "#d95c29", mote: "rgba(173,158,143,0.38)" },
  crypt: { bg: "#0c0f16", floor: "#151a25", floorAlt: "#111620", wall: "#263040", accent: "#2e8557", mote: "rgba(71,158,112,0.36)" },
  keep: { bg: "#181a1f", floor: "#2a2c32", floorAlt: "#24262b", wall: "#47454a", accent: "#38a3b8", mote: "rgba(191,61,56,0.40)" },
  hub: { bg: "#1e1912", floor: "#382f23", floorAlt: "#31281e", wall: "#574733", accent: "#f0c252", mote: "rgba(250,209,107,0.38)" },
  caldera: { bg: "#17100e", floor: "#281d1a", floorAlt: "#221815", wall: "#422e26", accent: "#f57a2e", mote: "rgba(250,166,64,0.42)" },
};

const RARITY_COLORS: Record<string, string> = {
  Common: "#f3df96",
  Magic: "#5994ff",
  Rare: "#f5cc4c",
  Unique: "#eb7d29",
};

const DAMAGE_COLORS: Record<string, string> = {
  Fire: "#d94a2a",
  Cold: "#389cbd",
  Lightning: "#6ba4f0",
  Chaos: "#ad6be1",
  Acid: "#52cc6b",
};

export interface RenderState {
  decodedTiles: Uint8Array | null;
  lastSeed: number;
  smoothPlayer: Vec2Dto | null;
  smoothCamera: Vec2Dto | null;
  lastTickServerPos: Vec2Dto | null;
  lastTickTimeMs: number;
  playerVel: Vec2Dto;
  smoothMonsters: Map<string, Vec2Dto>;
  smoothOthers: Map<string, Vec2Dto>;
  motes: Array<{ x: number; y: number }>;
  hoverWorld: Vec2Dto | null;
  pointerScreen: Vec2Dto | null;
  altHeld: boolean;
  hoveredRangeMeters: number | null;
  shakeTimer: number;
  lastCritCount: number;
}

export function createRenderState(): RenderState {
  const motes: Array<{ x: number; y: number }> = [];
  for (let i = 0; i < 48; i++) {
    motes.push({ x: Math.random() * 1920, y: Math.random() * 1080 });
  }
  return {
    decodedTiles: null,
    lastSeed: -1,
    smoothPlayer: null,
    smoothCamera: null,
    lastTickServerPos: null,
    lastTickTimeMs: 0,
    playerVel: { x: 0, y: 0 },
    smoothMonsters: new Map(),
    smoothOthers: new Map(),
    motes,
    hoverWorld: null,
    pointerScreen: null,
    altHeld: false,
    hoveredRangeMeters: null,
    shakeTimer: 0,
    lastCritCount: 0,
  };
}

export function decodeBase64Bytes(b64: string): Uint8Array {
  if (!b64) return new Uint8Array(0);
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}

export function getCameraCenter(state: RenderState, tick: WorldTickSnapshot | null): Vec2Dto {
  return state.smoothCamera ?? state.smoothPlayer ?? tick?.player.position ?? { x: 0, y: 0 };
}

export function worldToScreen(
  world: Vec2Dto,
  cam: Vec2Dto,
  width: number,
  height: number,
  zoom = 1.0,
  pitch = 0.5
): Vec2Dto {
  const halfW = ISO_HALF_W * zoom;
  const halfH = halfW * pitch;
  const dx = world.x - cam.x;
  const dy = world.y - cam.y;
  return {
    x: width * 0.5 + (dx - dy) * halfW,
    y: height * 0.48 + (dx + dy) * halfH,
  };
}

export function screenToWorld(
  sx: number,
  sy: number,
  cam: Vec2Dto,
  width: number,
  height: number,
  zoom = 1.0,
  pitch = 0.5
): Vec2Dto {
  const halfW = ISO_HALF_W * zoom;
  const halfH = halfW * pitch;
  const rx = (sx - width * 0.5) / halfW;
  const ry = (sy - height * 0.48) / halfH;
  return {
    x: cam.x + 0.5 * (rx + ry),
    y: cam.y + 0.5 * (ry - rx),
  };
}

function tileAt(terrain: MapTerrainSnapshot, tiles: Uint8Array | null, wx: number, wy: number): number {
  if (!tiles || terrain.width <= 0 || terrain.height <= 0) return 1;
  const gx = Math.floor(wx) - terrain.originX;
  const gy = Math.floor(wy) - terrain.originY;
  if (gx < 0 || gy < 0 || gx >= terrain.width || gy >= terrain.height) return 0;
  return tiles[gy * terrain.width + gx];
}

function drawDiamond(
  ctx: CanvasRenderingContext2D,
  p0: Vec2Dto,
  p1: Vec2Dto,
  p2: Vec2Dto,
  p3: Vec2Dto,
  fill: string,
  stroke?: string
): void {
  ctx.beginPath();
  ctx.moveTo(p0.x, p0.y);
  ctx.lineTo(p1.x, p1.y);
  ctx.lineTo(p2.x, p2.y);
  ctx.lineTo(p3.x, p3.y);
  ctx.closePath();
  ctx.fillStyle = fill;
  ctx.fill();
  if (stroke) {
    ctx.strokeStyle = stroke;
    ctx.lineWidth = 1;
    ctx.stroke();
  }
}

export function findNpcAtWorld(world: Vec2Dto, npcs: readonly NpcDto[], radius = 1.65): NpcDto | null {
  let best: NpcDto | null = null;
  let bestDist = radius;
  for (const npc of npcs) {
    const dist = Math.hypot(world.x - npc.worldX, world.y - npc.worldY);
    if (dist <= bestDist) {
      bestDist = dist;
      best = npc;
    }
  }
  return best;
}

export function renderArena(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  dt: number,
  elapsed: number,
  terrain: MapTerrainSnapshot | null,
  tick: WorldTickSnapshot | null,
  state: RenderState,
  settingsOverride?: GameSettings,
  npcs: readonly NpcDto[] = [],
  npcQuestMarkers?: Readonly<Record<string, string>>
): void {
  const settings = settingsOverride ?? getGameSettings();
  const zoom = settings.cameraZoom;
  const pitch = settings.isoPitch;
  const halfW = ISO_HALF_W * zoom;
  const halfH = halfW * pitch;
  const w2s = (pt: Vec2Dto, c: Vec2Dto) => worldToScreen(pt, c, width, height, zoom, pitch);

  const tilesetKey = terrain?.tileset ?? "fields";
  const pal = PALETTES[tilesetKey] ?? PALETTES.fields;

  ctx.fillStyle = pal.bg;
  ctx.fillRect(0, 0, width, height);

  if (!terrain || !tick) {
    ctx.fillStyle = "#9e9486";
    ctx.font = "600 14px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    ctx.fillText("Connecting to world instance...", width * 0.5, height * 0.5);
    return;
  }

  if (state.lastSeed !== terrain.areaSeed) {
    state.decodedTiles = decodeBase64Bytes(terrain.tilesBase64);
    state.lastSeed = terrain.areaSeed;
    state.smoothPlayer = { ...tick.player.position };
    state.smoothCamera = { ...tick.player.position };
    state.lastTickServerPos = { ...tick.player.position };
    state.lastTickTimeMs = performance.now();
    state.playerVel = { x: 0, y: 0 };
    state.smoothMonsters.clear();
    state.smoothOthers.clear();
  }

  const serverPos = tick.player.position;
  const prevSrv = state.lastTickServerPos;
  const arrivedDx = prevSrv ? serverPos.x - prevSrv.x : 0;
  const arrivedDy = prevSrv ? serverPos.y - prevSrv.y : 0;
  if (!prevSrv || Math.hypot(arrivedDx, arrivedDy) > 0.0001) {
    const nowMs = performance.now();
    if (state.lastTickServerPos && state.lastTickTimeMs > 0) {
      const dtSec = Math.max(0.016, Math.min(0.25, (nowMs - state.lastTickTimeMs) / 1000));
      const dist = Math.hypot(arrivedDx, arrivedDy);
      if (dist > 6) {
        state.playerVel = { x: 0, y: 0 };
      } else {
        let vx = arrivedDx / dtSec;
        let vy = arrivedDy / dtSec;
        const speed = Math.hypot(vx, vy);
        if (speed > 12) {
          const scale = 12 / speed;
          vx *= scale;
          vy *= scale;
        }
        state.playerVel = { x: vx, y: vy };
      }
    }
    state.lastTickServerPos = { ...serverPos };
    state.lastTickTimeMs = nowMs;
  }

  const camRate = settings.cameraSmoothing === "instant" ? 40 : settings.cameraSmoothing === "cinematic" ? 5 : 11;
  const playerAlpha = 1 - Math.exp(-18 * dt);
  const camAlpha = 1 - Math.exp(-camRate * dt);
  const entityAlpha = 1 - Math.exp(-14 * dt);

  let targetX = serverPos.x;
  let targetY = serverPos.y;
  const moveTarget = tick.player.moveTarget;
  if (moveTarget) {
    const toX = moveTarget.x - serverPos.x;
    const toY = moveTarget.y - serverPos.y;
    const toDist = Math.hypot(toX, toY);
    if (toDist > 0.08) {
      const vx = state.playerVel.x;
      const vy = state.playerVel.y;
      const speed = Math.hypot(vx, vy);
      const leadSec = speed > 1e-6 ? Math.min(0.055, toDist / speed) : 0;
      let ex = serverPos.x + vx * leadSec;
      let ey = serverPos.y + vy * leadSec;
      const along = ((ex - serverPos.x) * toX + (ey - serverPos.y) * toY) / (toDist * toDist);
      if (along >= 1) {
        ex = moveTarget.x;
        ey = moveTarget.y;
      } else if (along < 0) {
        ex = serverPos.x;
        ey = serverPos.y;
      }
      targetX = ex;
      targetY = ey;
    }
  }

  if (!state.smoothPlayer || Math.hypot(state.smoothPlayer.x - serverPos.x, state.smoothPlayer.y - serverPos.y) > 6) {
    state.smoothPlayer = { ...serverPos };
    state.smoothCamera = { ...serverPos };
    state.playerVel = { x: 0, y: 0 };
  } else {
    state.smoothPlayer.x += (targetX - state.smoothPlayer.x) * playerAlpha;
    state.smoothPlayer.y += (targetY - state.smoothPlayer.y) * playerAlpha;
  }

  let camTargetX = state.smoothPlayer.x;
  let camTargetY = state.smoothPlayer.y;
  if (settings.cursorLookAhead > 0 && state.pointerScreen) {
    const nx = (state.pointerScreen.x / Math.max(1, width)) * 2 - 1;
    const ny = (state.pointerScreen.y / Math.max(1, height)) * 2 - 1;
    const strength = settings.cursorLookAhead * 6.0;
    camTargetX += (nx + ny) * 0.5 * strength;
    camTargetY += (ny - nx) * 0.5 * strength;
  }

  if (!state.smoothCamera) {
    state.smoothCamera = { x: camTargetX, y: camTargetY };
  } else {
    state.smoothCamera.x += (camTargetX - state.smoothCamera.x) * camAlpha;
    state.smoothCamera.y += (camTargetY - state.smoothCamera.y) * camAlpha;
  }

  // Trigger subtle screen shake on new crit numbers
  const critCount = tick.floatingNumbers.filter((fn) => fn.isCritical).length;
  if (critCount > state.lastCritCount && settings.screenShake > 0) {
    state.shakeTimer = Math.max(state.shakeTimer, 0.14);
  }
  state.lastCritCount = critCount;
  if (state.shakeTimer > 0) state.shakeTimer = Math.max(0, state.shakeTimer - dt);
  const shakeMag = state.shakeTimer > 0 ? state.shakeTimer * 26 * settings.screenShake : 0;
  const baseCam = getCameraCenter(state, tick);
  const cam: Vec2Dto = shakeMag > 0.01
    ? {
        x: baseCam.x + Math.sin(elapsed * 73) * shakeMag * 0.015,
        y: baseCam.y + Math.cos(elapsed * 61) * shakeMag * 0.015,
      }
    : baseCam;

  const aliveIds = new Set<string>();
  for (const m of tick.monsters) {
    aliveIds.add(m.id);
    const prev = state.smoothMonsters.get(m.id);
    if (!prev) {
      state.smoothMonsters.set(m.id, { ...m.position });
    } else {
      prev.x += (m.position.x - prev.x) * entityAlpha;
      prev.y += (m.position.y - prev.y) * entityAlpha;
    }
  }
  for (const id of state.smoothMonsters.keys()) {
    if (!aliveIds.has(id)) state.smoothMonsters.delete(id);
  }

  const otherIds = new Set<string>();
  for (const o of tick.otherPlayers ?? []) {
    otherIds.add(o.characterId);
    const prev = state.smoothOthers.get(o.characterId);
    if (!prev) {
      state.smoothOthers.set(o.characterId, { ...o.position });
    } else {
      prev.x += (o.position.x - prev.x) * entityAlpha;
      prev.y += (o.position.y - prev.y) * entityAlpha;
    }
  }
  for (const id of state.smoothOthers.keys()) {
    if (!otherIds.has(id)) state.smoothOthers.delete(id);
  }

  const floorImg = getTilesetImage(terrain.areaId) ?? getTilesetImage(
    tilesetKey === "crypt" ? "AR02" : tilesetKey === "keep" ? "AR03" : tilesetKey === "hub" ? "AR04" : "AR01"
  );
  const wallImg = getTilesetImage(tilesetKey === "crypt" || tilesetKey === "keep" || tilesetKey === "hub" ? "TILE_WALL_BRICK" : "TILE_WALL_STONE");
  const waterImg = getTilesetImage("TILE_WATER");
  const bridgeImg = getTilesetImage("TILE_BRIDGE");

  // L0 Terrain tiles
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
        fill = tick.isBossDoorLocked ? "#6e251c" : "#1f5e4b";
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

      // Isometric wall cap height hint
      if (settings.showShadows && (t === 2 || t === 6)) {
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
  ctx.strokeStyle = "#f3df96";
  ctx.lineWidth = 2;
  ctx.stroke();
  const waypointImg = getPropImage("PROP_WAYPOINT");
  if (waypointImg) ctx.drawImage(waypointImg, cp.x - 23 * zoom, cp.y - 23 * zoom, 46 * zoom, 46 * zoom);
  ctx.fillStyle = "#f3df96";
  ctx.font = "600 10px Segoe UI, sans-serif";
  ctx.textAlign = "center";
  ctx.fillText("Waypoint", cp.x, cp.y - (waypointImg ? 29 : 17) * zoom);

  // Exit portal
  if (terrain.exitPortalPosition) {
    const ex = w2s(terrain.exitPortalPosition, cam);
    const col = tick.isExitUnlocked ? "#f3df96" : "#d94a2a";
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
    const col = obj.isCorruptedShrine ? "#ad6be1" : obj.kind === "Wellspring" ? "#389cbd" : "#f3df96";
    const propId = obj.kind === "Wellspring"
      ? "PROP_WELLSPRING"
      : obj.kind === "DevotionShrine" || obj.isCorruptedShrine
        ? "PROP_SHRINE"
        : /riftgate|obelisk|waypoint/i.test(`${obj.kind} ${obj.displayName}`)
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

  // Ground loot nameplates (multi-criteria LootFilter + dynamic width + vertical loot beams + anti-overlap)
  const usedLabelBoxes: Array<{ x: number; y: number; w: number }> = [];
  for (const loot of tick.groundLoot) {
    const evalRes = evaluateGroundLoot(loot, settings.lootFilter, settings.autoPickupFilter, state.altHeld);
    if (!evalRes.visible) continue;
    const pt = w2s(loot.position, cam);
    const col = evalRes.beamColor ?? RARITY_COLORS[loot.rarity] ?? "#f3df96";

    if (evalRes.beamColor && (evalRes.highlight || loot.rarity === "Unique" || loot.rarity === "Rare")) {
      ctx.save();
      ctx.globalAlpha = evalRes.category === "Unique" || evalRes.category === "FlameCrystal" ? 0.45 : 0.25;
      const grad = ctx.createLinearGradient(pt.x, pt.y, pt.x, pt.y - 68 * zoom);
      grad.addColorStop(0, evalRes.beamColor);
      grad.addColorStop(1, "rgba(0,0,0,0)");
      ctx.fillStyle = grad;
      ctx.fillRect(pt.x - 3 * zoom, pt.y - 68 * zoom, 6 * zoom, 68 * zoom);
      ctx.restore();
    }

    ctx.font = "600 10px Segoe UI, sans-serif";
    const textW = Math.ceil(ctx.measureText(loot.displayName).width);
    const boxW = Math.min(240, Math.max(96, textW + 30));
    const boxH = 20;
    let labelY = pt.y - 22;
    for (let guard = 0; guard < 6; guard++) {
      const collides = usedLabelBoxes.some(
        (b) => Math.abs(b.x - pt.x) < (b.w + boxW) * 0.45 && Math.abs(b.y - labelY) < boxH + 2
      );
      if (!collides) break;
      labelY -= boxH + 3;
    }
    usedLabelBoxes.push({ x: pt.x, y: labelY, w: boxW });

    ctx.fillStyle = "rgba(23,20,17,0.94)";
    ctx.strokeStyle = col;
    ctx.lineWidth = evalRes.highlight ? 2 : 1.3;
    ctx.fillRect(pt.x - boxW / 2, labelY, boxW, boxH);
    ctx.strokeRect(pt.x - boxW / 2, labelY, boxW, boxH);
    const img = getItemImage(loot.baseItemId, loot.uniqueId);
    if (img) ctx.drawImage(img, pt.x - boxW / 2 + 4, labelY + 2, 16, 16);
    ctx.fillStyle = col;
    ctx.textAlign = "left";
    ctx.fillText(loot.displayName, pt.x - boxW / 2 + 23, labelY + 13);
  }

  // Skill visual pings
  if (settings.vfxLevel !== "low") {
    const alphaScale = settings.vfxLevel === "medium" ? 0.6 : 1.0;
    for (const vp of tick.visualPings) {
      const fade = Math.max(0, Math.min(1, vp.remainingSeconds / Math.max(0.01, vp.totalSeconds)));
      const pt = w2s(vp.center, cam);
      const col = DAMAGE_COLORS[vp.damageType] ?? "#2eb08a";
      ctx.save();
      ctx.globalAlpha = 0.25 * fade * alphaScale;
      ctx.beginPath();
      ctx.ellipse(pt.x, pt.y, vp.radiusMeters * halfW * 0.9, vp.radiusMeters * halfH * 0.9, 0, 0, Math.PI * 2);
      ctx.fillStyle = col;
      ctx.fill();
      ctx.globalAlpha = 0.8 * fade * alphaScale;
      ctx.strokeStyle = col;
      ctx.lineWidth = 2;
      ctx.stroke();
      ctx.restore();
    }
  }

  // Optional skill range indicator ring around player
  const ringMeters = state.hoveredRangeMeters ?? (settings.showSkillRangeRing === "always" ? 11.5 : null);
  if (settings.showSkillRangeRing !== "off" && ringMeters && ringMeters > 0) {
    const pCenter = w2s(state.smoothPlayer, cam);
    ctx.save();
    ctx.beginPath();
    ctx.ellipse(pCenter.x, pCenter.y, ringMeters * halfW, ringMeters * halfH, 0, 0, Math.PI * 2);
    ctx.setLineDash([6, 5]);
    ctx.strokeStyle = "rgba(232,195,106,0.48)";
    ctx.lineWidth = 1.5;
    ctx.stroke();
    ctx.restore();
  }

  // Monsters & Bosses
  for (const m of tick.monsters) {
    const mp = state.smoothMonsters.get(m.id) ?? m.position;
    const pos = w2s(mp, cam);
    const isBoss = m.kind === "Boss";
    const isElite = m.kind === "EliteMonster";
    const r = (isBoss ? 25 : isElite ? 16 : 12) * zoom;

    if (settings.showShadows) {
      ctx.beginPath();
      ctx.ellipse(pos.x, pos.y + r * 0.55, r * 0.85, r * 0.35, 0, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(0,0,0,0.45)";
      ctx.fill();
    }

    const spr = getCombatantImage(m.templateId);
    if (spr) {
      ctx.drawImage(spr, pos.x - r, pos.y - r, r * 2, r * 2);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r, 0, Math.PI * 2);
      ctx.fillStyle = isBoss ? "#d94a2a" : isElite ? "#f5cc4c" : "#b0282a";
      ctx.fill();
    }

    ctx.beginPath();
    ctx.arc(pos.x, pos.y, r + 2, 0, Math.PI * 2);
    ctx.strokeStyle = isBoss ? "#c8a24f" : "#4f4234";
    ctx.lineWidth = 1.8;
    ctx.stroke();

    if (m.isImmuneToDamage) {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r + 8, 0, Math.PI * 2);
      ctx.strokeStyle = "#389cbd";
      ctx.lineWidth = 2.5;
      ctx.stroke();
    }

    const damaged = m.health < m.maxHealth - 0.5;
    const showHpBar =
      settings.healthBars === "always" ||
      (settings.healthBars === "damaged" && (damaged || isBoss || isElite)) ||
      (settings.healthBars === "boss" && isBoss);
    const barW = isBoss ? 92 : isElite ? 58 : 38;
    if (showHpBar) {
      const hpPct = m.maxHealth > 0 ? Math.max(0, Math.min(1, m.health / m.maxHealth)) : 0;
      ctx.fillStyle = "#0e0c0b";
      ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
      ctx.fillStyle = "#b0282a";
      ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW * hpPct, 6);
      ctx.strokeStyle = "#4f4234";
      ctx.strokeRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
    }

    if (isBoss || isElite) {
      const label = isBoss ? `${m.name} (P${m.bossPhase})` : m.name;
      ctx.font = "600 11px Segoe UI, sans-serif";
      ctx.textAlign = "center";
      ctx.fillStyle = isBoss ? "#e8c36a" : "#f5cc4c";
      ctx.fillText(label, pos.x, pos.y - r - 20);
    }
    if (m.dotCount > 0) {
      ctx.font = "600 10px Segoe UI, sans-serif";
      ctx.textAlign = "left";
      ctx.fillStyle = "#ad6be1";
      ctx.fillText(`DoT×${m.dotCount}`, pos.x + barW / 2 + 5, pos.y - r - 8);
    }
  }

  // Fellow players (properly scaled by camera zoom!)
  for (const o of tick.otherPlayers ?? []) {
    const op = state.smoothOthers.get(o.characterId) ?? o.position;
    const oScreen = w2s(op, cam);

    const auraFill = !o.isAlive
      ? "rgba(140,130,120,0.22)"
      : o.inCombat
        ? "rgba(232,195,106,0.22)"
        : "rgba(92,196,232,0.24)";
    const auraStroke = !o.isAlive ? "#8a8177" : o.inCombat ? "#e8c36a" : "#5cc4e8";
    ctx.beginPath();
    ctx.arc(oScreen.x, oScreen.y, 19 * zoom, 0, Math.PI * 2);
    ctx.fillStyle = auraFill;
    ctx.fill();
    ctx.strokeStyle = auraStroke;
    ctx.lineWidth = 2;
    ctx.stroke();

    const otherSheet = getHeroSheetImage(o.archetype);
    if (otherSheet) {
      const frame = Math.floor(elapsed * (o.inCombat ? 9 : 5)) % 4;
      const row = o.inCombat ? 2 : 0;
      const fw = otherSheet.width / 4;
      const fh = otherSheet.height / 4;
      ctx.save();
      ctx.globalAlpha = o.isAlive ? 0.94 : 0.45;
      ctx.drawImage(otherSheet, frame * fw, row * fh, fw, fh, oScreen.x - 22 * zoom, oScreen.y - 26 * zoom, 44 * zoom, 44 * zoom);
      ctx.restore();
    } else {
      const otherImg = getHeroSpriteImage(o.archetype);
      if (otherImg) {
        ctx.save();
        ctx.globalAlpha = o.isAlive ? 0.94 : 0.45;
        ctx.drawImage(otherImg, oScreen.x - 20 * zoom, oScreen.y - 24 * zoom, 40 * zoom, 40 * zoom);
        ctx.restore();
      } else {
        ctx.beginPath();
        ctx.arc(oScreen.x, oScreen.y, 11 * zoom, 0, Math.PI * 2);
        ctx.fillStyle = "#5cc4e8";
        ctx.fill();
      }
    }

    const otherHp = o.maxHealth > 0 ? Math.max(0, Math.min(1, o.health / o.maxHealth)) : 0;
    const oBarW = 44 * zoom;
    ctx.fillStyle = "#0e0c0b";
    ctx.fillRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW, 5);
    ctx.fillStyle = "#5cc4e8";
    ctx.fillRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW * otherHp, 5);
    ctx.strokeStyle = "#4f4234";
    ctx.lineWidth = 1;
    ctx.strokeRect(oScreen.x - oBarW / 2, oScreen.y - 26 * zoom, oBarW, 5);

    const oName = `${o.name} Lv.${o.level}`;
    ctx.font = "600 11px Segoe UI, sans-serif";
    const oBoxW = Math.max(88, Math.ceil(ctx.measureText(oName).width) + 14);
    ctx.fillStyle = "rgba(14,12,11,0.82)";
    ctx.fillRect(oScreen.x - oBoxW / 2, oScreen.y + 18 * zoom, oBoxW, 17);
    ctx.fillStyle = "#8cd9f5";
    ctx.textAlign = "center";
    ctx.fillText(oName, oScreen.x, oScreen.y + 18 * zoom + 12);
  }

  // Interactive canonical NPCs
  if (npcs.length > 0) {
    const hoveredNpc = state.hoverWorld ? findNpcAtWorld(state.hoverWorld, npcs) : null;
    for (const npc of npcs) {
      const nScreen = w2s({ x: npc.worldX, y: npc.worldY }, cam);
      const isHovered = hoveredNpc?.id === npc.id;
      const isHostileFaction = npc.faction === "Ashen Choir";
      const ringColor = isHostileFaction ? "#e06d53" : "#e8c36a";

      if (settings.showShadows) {
        ctx.beginPath();
        ctx.ellipse(nScreen.x, nScreen.y + 11 * zoom, 15 * zoom, 6 * zoom, 0, 0, Math.PI * 2);
        ctx.fillStyle = "rgba(0,0,0,0.46)";
        ctx.fill();
      }
      ctx.beginPath();
      ctx.arc(nScreen.x, nScreen.y, (isHovered ? 23 : 19) * zoom, 0, Math.PI * 2);
      ctx.fillStyle = isHovered
        ? (isHostileFaction ? "rgba(224,109,83,0.28)" : "rgba(232,195,106,0.28)")
        : "rgba(232,195,106,0.14)";
      ctx.fill();
      ctx.strokeStyle = ringColor;
      ctx.lineWidth = isHovered ? 2.4 : 1.4;
      ctx.stroke();

      const npcImg = getNpcSpriteImage(npc.spriteId);
      if (npcImg) {
        const size = 46 * zoom;
        ctx.drawImage(npcImg, nScreen.x - size / 2, nScreen.y - size * 0.66, size, size);
      } else {
        ctx.beginPath();
        ctx.arc(nScreen.x, nScreen.y - 6 * zoom, 11 * zoom, 0, Math.PI * 2);
        ctx.fillStyle = isHostileFaction ? "#b5483a" : "#c8a24f";
        ctx.fill();
      }

      // Interaction / quest marker (! Available, ? TurnIn, or diamond) above NPC
      const markerY = nScreen.y - 35 * zoom + Math.sin(elapsed * 3.5 + npc.worldX) * 2;
      const qMarker = npcQuestMarkers?.[npc.id];
      if (qMarker === "TurnIn" || qMarker === "Available") {
        ctx.font = "800 16px Segoe UI, sans-serif";
        ctx.textAlign = "center";
        ctx.fillStyle = "#0e0c0b";
        ctx.fillText(qMarker === "TurnIn" ? "?" : "!", nScreen.x + 1, markerY + 5);
        ctx.fillStyle = qMarker === "TurnIn" ? "#ffd166" : "#f5b841";
        ctx.fillText(qMarker === "TurnIn" ? "?" : "!", nScreen.x, markerY + 4);
      } else {
        ctx.beginPath();
        ctx.moveTo(nScreen.x, markerY - 5);
        ctx.lineTo(nScreen.x + 4, markerY);
        ctx.lineTo(nScreen.x, markerY + 5);
        ctx.lineTo(nScreen.x - 4, markerY);
        ctx.closePath();
        ctx.fillStyle = isHovered ? "#fff2c2" : ringColor;
        ctx.fill();
      }

      ctx.font = isHovered ? "700 11px Segoe UI, sans-serif" : "600 11px Segoe UI, sans-serif";
      const tag = npc.quickActionScreen ? `${npc.name} [${npc.quickActionScreen}]` : npc.name;
      const boxW = Math.max(84, Math.ceil(ctx.measureText(tag).width) + 14);
      ctx.fillStyle = isHovered ? "rgba(28,22,14,0.95)" : "rgba(14,12,11,0.82)";
      ctx.fillRect(nScreen.x - boxW / 2, nScreen.y + 17 * zoom, boxW, 17);
      ctx.strokeStyle = isHovered ? ringColor : "rgba(232,195,106,0.35)";
      ctx.lineWidth = 1;
      ctx.strokeRect(nScreen.x - boxW / 2, nScreen.y + 17 * zoom, boxW, 17);
      ctx.fillStyle = isHovered ? "#fff2c2" : ringColor;
      ctx.textAlign = "center";
      ctx.fillText(tag, nScreen.x, nScreen.y + 17 * zoom + 12);
    }
  }

  // Player Hero
  const pScreen = w2s(state.smoothPlayer, cam);
  if (settings.showShadows) {
    ctx.beginPath();
    ctx.ellipse(pScreen.x, pScreen.y + 11 * zoom, 15 * zoom, 6 * zoom, 0, 0, Math.PI * 2);
    ctx.fillStyle = "rgba(0,0,0,0.48)";
    ctx.fill();
  }
  ctx.beginPath();
  ctx.arc(pScreen.x, pScreen.y, 20 * zoom, 0, Math.PI * 2);
  ctx.fillStyle = "rgba(46,176,138,0.22)";
  ctx.fill();
  ctx.strokeStyle = "#2eb08a";
  ctx.lineWidth = 2;
  ctx.stroke();

  const heroSheet = getHeroSheetImage(tick.player.archetype);
  if (heroSheet) {
    const moving = Math.hypot(state.playerVel.x, state.playerVel.y) > 0.25;
    const recentPing = tick.visualPings.some((vp) => vp.totalSeconds - vp.remainingSeconds < 0.28);
    const animRow = recentPing ? 2 : moving ? 1 : tick.player.inCombat ? 3 : 0;
    const fps = animRow === 2 ? 12 : animRow === 1 ? 10 : animRow === 3 ? 7 : 5;
    const frame = Math.floor(elapsed * fps) % 4;
    const fw = heroSheet.width / 4;
    const fh = heroSheet.height / 4;
    ctx.drawImage(heroSheet, frame * fw, animRow * fh, fw, fh, pScreen.x - 24 * zoom, pScreen.y - 30 * zoom, 48 * zoom, 48 * zoom);
  } else {
    const heroImg = getHeroSpriteImage(tick.player.archetype);
    if (heroImg) {
      ctx.drawImage(heroImg, pScreen.x - 22 * zoom, pScreen.y - 26 * zoom, 44 * zoom, 44 * zoom);
    } else {
      ctx.beginPath();
      ctx.arc(pScreen.x, pScreen.y, 12 * zoom, 0, Math.PI * 2);
      ctx.fillStyle = "#4bd4aa";
      ctx.fill();
    }
  }

  const grace = tick.player.respawnGraceRemainingSeconds ?? 0;
  if (grace > 0) {
    ctx.save();
    ctx.beginPath();
    ctx.arc(pScreen.x, pScreen.y, 25 + Math.sin(elapsed * 6) * 1.5, 0, Math.PI * 2);
    ctx.fillStyle = "rgba(232,195,106,0.16)";
    ctx.fill();
    ctx.setLineDash([5, 4]);
    ctx.strokeStyle = "#e8c36a";
    ctx.lineWidth = 2.2;
    ctx.stroke();
    ctx.restore();

    const graceLabel = `Protected ${Math.ceil(grace)}s`;
    ctx.font = "600 11px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    ctx.fillStyle = "#000";
    ctx.fillText(graceLabel, pScreen.x + 1, pScreen.y - 30 + 1);
    ctx.fillStyle = "#e8c36a";
    ctx.fillText(graceLabel, pScreen.x, pScreen.y - 30);
  }

  ctx.fillStyle = "rgba(14,12,11,0.82)";
  ctx.fillRect(pScreen.x - 56, pScreen.y + 18, 112, 17);
  ctx.fillStyle = "#ede7db";
  ctx.font = "600 11px Segoe UI, sans-serif";
  ctx.textAlign = "center";
  ctx.fillText(`${tick.player.name} Lv.${tick.player.level}`, pScreen.x, pScreen.y + 30);

  // Floating damage numbers
  if (settings.damageNumbers !== "off") {
    for (const fn of tick.floatingNumbers) {
      if (settings.damageNumbers === "crits" && !fn.isCritical) continue;
      const pt = w2s(fn.position, cam);
      const col = fn.isImmune ? "#389cbd" : fn.isCritical ? "#e8c36a" : fn.isDot ? "#ad6be1" : "#ede7db";
      ctx.font = fn.isCritical ? "700 16px Segoe UI, sans-serif" : "600 13px Segoe UI, sans-serif";
      ctx.textAlign = "center";
      ctx.fillStyle = "#000";
      ctx.fillText(fn.text, pt.x + 1, pt.y - 29);
      ctx.fillStyle = col;
      ctx.fillText(fn.text, pt.x, pt.y - 30);
    }
  }

  // Ambient ash motes
  const moteLimit = settings.vfxLevel === "low" ? 12 : settings.vfxLevel === "medium" ? 28 : state.motes.length;
  ctx.fillStyle = pal.mote;
  for (let i = 0; i < Math.min(moteLimit, state.motes.length); i++) {
    const mote = state.motes[i];
    mote.x += 16 * dt;
    mote.y += 28 * dt;
    if (mote.x > width) mote.x -= width;
    if (mote.y > height) mote.y -= height;
    ctx.beginPath();
    ctx.arc(mote.x, mote.y, 1.5, 0, Math.PI * 2);
    ctx.fill();
  }
}
