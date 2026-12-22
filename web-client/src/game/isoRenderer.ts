import type { MapTerrainSnapshot, Vec2Dto, WorldTickSnapshot } from "../api/types";
import { getCombatantImage, getHeroSpriteImage, getItemImage, getPropImage, getTilesetImage } from "./assetLoader";
import { SkillVfxSystem } from "./skillVfx";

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
  vfx: SkillVfxSystem;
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
    vfx: new SkillVfxSystem(),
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
  height: number
): Vec2Dto {
  const dx = world.x - cam.x;
  const dy = world.y - cam.y;
  return {
    x: width * 0.5 + (dx - dy) * ISO_HALF_W,
    y: height * 0.48 + (dx + dy) * ISO_HALF_H,
  };
}

export function screenToWorld(
  sx: number,
  sy: number,
  cam: Vec2Dto,
  width: number,
  height: number
): Vec2Dto {
  const rx = (sx - width * 0.5) / ISO_HALF_W;
  const ry = (sy - height * 0.48) / ISO_HALF_H;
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

export function renderArena(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  dt: number,
  elapsed: number,
  terrain: MapTerrainSnapshot | null,
  tick: WorldTickSnapshot | null,
  state: RenderState
): void {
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

  state.vfx.ingest(tick.visualPings);
  state.vfx.update(dt);
  ctx.save();
  ctx.translate(state.vfx.shake.x, state.vfx.shake.y);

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

  const playerAlpha = 1 - Math.exp(-18 * dt);
  const camAlpha = 1 - Math.exp(-11 * dt);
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

  if (!state.smoothCamera) {
    state.smoothCamera = { ...state.smoothPlayer };
  } else {
    state.smoothCamera.x += (state.smoothPlayer.x - state.smoothCamera.x) * camAlpha;
    state.smoothCamera.y += (state.smoothPlayer.y - state.smoothCamera.y) * camAlpha;
  }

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

  const cam = getCameraCenter(state, tick);
  const floorImg = getTilesetImage(terrain.areaId) ?? getTilesetImage(
    tilesetKey === "crypt" ? "AR02" : tilesetKey === "keep" ? "AR03" : tilesetKey === "hub" ? "AR04" : "AR01"
  );
  const wallImg = getTilesetImage(tilesetKey === "crypt" || tilesetKey === "keep" || tilesetKey === "hub" ? "TILE_WALL_BRICK" : "TILE_WALL_STONE");
  const waterImg = getTilesetImage("TILE_WATER");
  const bridgeImg = getTilesetImage("TILE_BRIDGE");

  // L0 Terrain tiles
  const minU = Math.floor(cam.x) - 19;
  const maxU = minU + 38;
  const minV = Math.floor(cam.y) - 19;
  const maxV = minV + 38;

  for (let u = minU; u <= maxU; u++) {
    for (let v = minV; v <= maxV; v++) {
      const t = tileAt(terrain, state.decodedTiles, u + 0.5, v + 0.5);
      if (t === 0) continue;

      const p0 = worldToScreen({ x: u, y: v }, cam, width, height);
      const p1 = worldToScreen({ x: u + 1, y: v }, cam, width, height);
      const p2 = worldToScreen({ x: u + 1, y: v + 1 }, cam, width, height);
      const p3 = worldToScreen({ x: u, y: v + 1 }, cam, width, height);

      if (p2.x < -64 || p0.x > width + 64 || p2.y < -64 || p0.y > height + 64) continue;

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
        ctx.drawImage(tex, p3.x, p0.y, ISO_HALF_W * 2, ISO_HALF_H * 2);
        ctx.restore();
      }

      // Isometric wall cap height hint
      if (t === 2 || t === 6) {
        const capH = 14;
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
    const p0 = worldToScreen({ x: hu, y: hv }, cam, width, height);
    const p1 = worldToScreen({ x: hu + 1, y: hv }, cam, width, height);
    const p2 = worldToScreen({ x: hu + 1, y: hv + 1 }, cam, width, height);
    const p3 = worldToScreen({ x: hu, y: hv + 1 }, cam, width, height);
    drawDiamond(ctx, p0, p1, p2, p3, "rgba(200,162,79,0.12)", "rgba(232,195,106,0.6)");
  }

  // Move target marker
  if (tick.player.moveTarget) {
    const mt = worldToScreen(tick.player.moveTarget, cam, width, height);
    ctx.beginPath();
    ctx.arc(mt.x, mt.y, 7 + Math.sin(elapsed * 8) * 2, 0, Math.PI * 2);
    ctx.strokeStyle = "rgba(46,176,138,0.85)";
    ctx.lineWidth = 1.5;
    ctx.stroke();
  }

  // Checkpoint beacon
  const cp = worldToScreen(terrain.activeCheckpoint, cam, width, height);
  ctx.beginPath();
  ctx.arc(cp.x, cp.y, 13, 0, Math.PI * 2);
  ctx.fillStyle = "rgba(243,223,150,0.22)";
  ctx.fill();
  ctx.strokeStyle = "#f3df96";
  ctx.lineWidth = 2;
  ctx.stroke();
  const waypointImg = getPropImage("PROP_WAYPOINT");
  if (waypointImg) ctx.drawImage(waypointImg, cp.x - 23, cp.y - 23, 46, 46);
  ctx.fillStyle = "#f3df96";
  ctx.font = "600 10px Segoe UI, sans-serif";
  ctx.textAlign = "center";
  ctx.fillText("Waypoint", cp.x, cp.y - (waypointImg ? 29 : 17));

  // Exit portal
  if (terrain.exitPortalPosition) {
    const ex = worldToScreen(terrain.exitPortalPosition, cam, width, height);
    const col = tick.isExitUnlocked ? "#f3df96" : "#d94a2a";
    ctx.beginPath();
    ctx.arc(ex.x, ex.y, 20, 0, Math.PI * 2);
    ctx.fillStyle = tick.isExitUnlocked ? "rgba(243,223,150,0.24)" : "rgba(217,74,42,0.24)";
    ctx.fill();
    ctx.strokeStyle = col;
    ctx.lineWidth = 2.5;
    ctx.stroke();
    const portalImg = getPropImage(tick.isExitUnlocked ? "PROP_PORTAL_OPEN" : "PROP_PORTAL_LOCKED");
    if (portalImg) ctx.drawImage(portalImg, ex.x - 27, ex.y - 34, 54, 54);
    ctx.fillStyle = col;
    ctx.font = "600 12px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    const label = terrain.nextExitAreaId
      ? tick.isExitUnlocked ? `Exit -> ${terrain.nextExitAreaId}` : `Exit -> ${terrain.nextExitAreaId} [LOCKED]`
      : "Exit Portal";
    ctx.fillText(label, ex.x, ex.y - (portalImg ? 40 : 26));
  }

  // Interactives (Shrines, Troves, Hub Stations, Supply Cache)
  for (const obj of tick.interactives) {
    if (obj.isActivated) continue;
    const pos = worldToScreen(obj.position, cam, width, height);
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
      ctx.drawImage(objImg, pos.x - 20, pos.y - 24, 40, 40);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, 12, 0, Math.PI * 2);
      ctx.fillStyle = "rgba(23,20,17,0.75)";
      ctx.fill();
      ctx.strokeStyle = col;
      ctx.lineWidth = 2;
      ctx.stroke();
    }
    ctx.font = "600 11px Segoe UI, sans-serif";
    ctx.fillStyle = col;
    ctx.textAlign = "center";
    ctx.fillText(obj.displayName, pos.x, pos.y - (objImg ? 29 : 17));
  }

  // Ground loot nameplates
  for (const loot of tick.groundLoot) {
    const pt = worldToScreen(loot.position, cam, width, height);
    const col = RARITY_COLORS[loot.rarity] ?? "#f3df96";
    ctx.fillStyle = "rgba(23,20,17,0.92)";
    ctx.strokeStyle = col;
    ctx.lineWidth = 1.5;
    ctx.fillRect(pt.x - 62, pt.y - 22, 124, 20);
    ctx.strokeRect(pt.x - 62, pt.y - 22, 124, 20);
    const img = getItemImage(loot.baseItemId, loot.uniqueId);
    if (img) ctx.drawImage(img, pt.x - 58, pt.y - 20, 16, 16);
    ctx.fillStyle = col;
    ctx.font = "600 10px Segoe UI, sans-serif";
    ctx.textAlign = "left";
    ctx.fillText(loot.displayName.slice(0, 18), pt.x - 39, pt.y - 8);
  }

  // Skill visual pings
  for (const vp of tick.visualPings) {
    if (state.vfx.handles(vp)) continue;
    const fade = Math.max(0, Math.min(1, vp.remainingSeconds / Math.max(0.01, vp.totalSeconds)));
    const pt = worldToScreen(vp.center, cam, width, height);
    const col = DAMAGE_COLORS[vp.damageType] ?? "#2eb08a";
    ctx.save();
    ctx.globalAlpha = 0.25 * fade;
    ctx.beginPath();
    ctx.ellipse(pt.x, pt.y, vp.radiusMeters * ISO_HALF_W * 0.9, vp.radiusMeters * ISO_HALF_H * 0.9, 0, 0, Math.PI * 2);
    ctx.fillStyle = col;
    ctx.fill();
    ctx.globalAlpha = 0.8 * fade;
    ctx.strokeStyle = col;
    ctx.lineWidth = 2;
    ctx.stroke();
    ctx.restore();
  }

  // Monsters & Bosses
  for (const m of tick.monsters) {
    const mp = state.smoothMonsters.get(m.id) ?? m.position;
    const pos = worldToScreen(mp, cam, width, height);
    const isBoss = m.kind === "Boss";
    const isElite = m.kind === "EliteMonster";
    const r = isBoss ? 25 : isElite ? 16 : 12;

    const spr = getCombatantImage(m.templateId);
    if (spr) {
      ctx.drawImage(spr, pos.x - r, pos.y - r, r * 2, r * 2);
    } else {
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r, 0, Math.PI * 2);
      ctx.fillStyle = isBoss ? "#d94a2a" : isElite ? "#f5cc4c" : "#b0282a";
      ctx.fill();
    }

    const flash = state.vfx.hitFlash(m.id);
    if (flash > 0) {
      ctx.save();
      ctx.globalAlpha = 0.85 * flash;
      ctx.fillStyle = "#ffffff";
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, r + 2, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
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

    const barW = isBoss ? 92 : isElite ? 58 : 38;
    const hpPct = m.maxHealth > 0 ? Math.max(0, Math.min(1, m.health / m.maxHealth)) : 0;
    ctx.fillStyle = "#0e0c0b";
    ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);
    ctx.fillStyle = "#b0282a";
    ctx.fillRect(pos.x - barW / 2, pos.y - r - 14, barW * hpPct, 6);
    ctx.strokeStyle = "#4f4234";
    ctx.strokeRect(pos.x - barW / 2, pos.y - r - 14, barW, 6);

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

  // Fellow players
  for (const o of tick.otherPlayers ?? []) {
    const op = state.smoothOthers.get(o.characterId) ?? o.position;
    const oScreen = worldToScreen(op, cam, width, height);

    const auraFill = !o.isAlive
      ? "rgba(140,130,120,0.22)"
      : o.inCombat
        ? "rgba(232,195,106,0.22)"
        : "rgba(92,196,232,0.24)";
    const auraStroke = !o.isAlive ? "#8a8177" : o.inCombat ? "#e8c36a" : "#5cc4e8";
    ctx.beginPath();
    ctx.arc(oScreen.x, oScreen.y, 19, 0, Math.PI * 2);
    ctx.fillStyle = auraFill;
    ctx.fill();
    ctx.strokeStyle = auraStroke;
    ctx.lineWidth = 2;
    ctx.stroke();

    const otherImg = getHeroSpriteImage(o.archetype);
    if (otherImg) {
      ctx.save();
      ctx.globalAlpha = o.isAlive ? 0.94 : 0.45;
      ctx.drawImage(otherImg, oScreen.x - 20, oScreen.y - 24, 40, 40);
      ctx.restore();
    } else {
      ctx.beginPath();
      ctx.arc(oScreen.x, oScreen.y, 11, 0, Math.PI * 2);
      ctx.fillStyle = "#5cc4e8";
      ctx.fill();
    }

    const otherHp = o.maxHealth > 0 ? Math.max(0, Math.min(1, o.health / o.maxHealth)) : 0;
    ctx.fillStyle = "#0e0c0b";
    ctx.fillRect(oScreen.x - 22, oScreen.y - 26, 44, 5);
    ctx.fillStyle = "#5cc4e8";
    ctx.fillRect(oScreen.x - 22, oScreen.y - 26, 44 * otherHp, 5);
    ctx.strokeStyle = "#4f4234";
    ctx.lineWidth = 1;
    ctx.strokeRect(oScreen.x - 22, oScreen.y - 26, 44, 5);

    ctx.fillStyle = "rgba(14,12,11,0.82)";
    ctx.fillRect(oScreen.x - 56, oScreen.y + 18, 112, 17);
    ctx.fillStyle = "#8cd9f5";
    ctx.font = "600 11px Segoe UI, sans-serif";
    ctx.textAlign = "center";
    ctx.fillText(`${o.name} Lv.${o.level}`, oScreen.x, oScreen.y + 30);
  }

  // Player Hero
  const pScreen = worldToScreen(state.smoothPlayer, cam, width, height);
  ctx.beginPath();
  ctx.arc(pScreen.x, pScreen.y, 20, 0, Math.PI * 2);
  ctx.fillStyle = "rgba(46,176,138,0.22)";
  ctx.fill();
  ctx.strokeStyle = "#2eb08a";
  ctx.lineWidth = 2;
  ctx.stroke();

  const heroImg = getHeroSpriteImage(tick.player.archetype);
  if (heroImg) {
    ctx.drawImage(heroImg, pScreen.x - 22, pScreen.y - 26, 44, 44);
  } else {
    ctx.beginPath();
    ctx.arc(pScreen.x, pScreen.y, 12, 0, Math.PI * 2);
    ctx.fillStyle = "#4bd4aa";
    ctx.fill();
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

  // Skill VFX layer (iso pixel space anchored at world origin)
  ctx.save();
  ctx.translate(width * 0.5 - (cam.x - cam.y) * ISO_HALF_W, height * 0.48 - (cam.x + cam.y) * ISO_HALF_H);
  state.vfx.draw(ctx);
  ctx.restore();

  // Floating damage numbers
  for (const fn of tick.floatingNumbers) {
    if ((fn.delaySeconds ?? 0) > 0) continue;
    const pt = worldToScreen(fn.position, cam, width, height);
    const col = fn.isImmune ? "#389cbd" : fn.isCritical ? "#e8c36a" : fn.isDot ? "#ad6be1" : "#ede7db";
    const pop = 1 + 0.7 * Math.max(0, 1 - (fn.totalSeconds - fn.remainingSeconds) / 0.15);
    ctx.font = `${fn.isCritical ? 700 : 600} ${Math.round((fn.isCritical ? 18 : 13) * pop)}px Segoe UI, sans-serif`;
    ctx.textAlign = "center";
    ctx.fillStyle = "#000";
    ctx.fillText(fn.text, pt.x + 1, pt.y - 29);
    ctx.fillStyle = col;
    ctx.fillText(fn.text, pt.x, pt.y - 30);
  }
  ctx.restore();

  // Ambient ash motes
  ctx.fillStyle = pal.mote;
  for (const mote of state.motes) {
    mote.x += 16 * dt;
    mote.y += 28 * dt;
    if (mote.x > width) mote.x -= width;
    if (mote.y > height) mote.y -= height;
    ctx.beginPath();
    ctx.arc(mote.x, mote.y, 1.5, 0, Math.PI * 2);
    ctx.fill();
  }
}
