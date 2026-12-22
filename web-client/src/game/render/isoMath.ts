import type { MapTerrainSnapshot, NpcDto, Vec2Dto, WorldTickSnapshot } from "../../api/types";

export const ISO_HALF_W = 32;
export const ISO_HALF_H = 16;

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

export function tileAt(terrain: MapTerrainSnapshot, tiles: Uint8Array | null, wx: number, wy: number): number {
  if (!tiles || terrain.width <= 0 || terrain.height <= 0) return 1;
  const gx = Math.floor(wx) - terrain.originX;
  const gy = Math.floor(wy) - terrain.originY;
  if (gx < 0 || gy < 0 || gx >= terrain.width || gy >= terrain.height) return 0;
  return tiles[gy * terrain.width + gx];
}

export function drawDiamond(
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
