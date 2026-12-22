import type { MapTerrainSnapshot, WorldTickSnapshot } from "../api/types";
import { decodeBase64Bytes } from "./isoRenderer";

let cachedSeed = -1;
let cachedTiles: Uint8Array | null = null;
let cachedExploredB64: string | null = null;
let cachedExplored: Uint8Array | null = null;

function isBitSet(bits: Uint8Array | null, idx: number): boolean {
  if (!bits) return false;
  const byteIdx = idx >> 3;
  if (byteIdx >= bits.length) return false;
  return (bits[byteIdx] & (1 << (idx & 7))) !== 0;
}

export function renderMinimap(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  terrain: MapTerrainSnapshot | null,
  tick: WorldTickSnapshot | null
): void {
  ctx.fillStyle = "#0a0908";
  ctx.fillRect(0, 0, width, height);
  if (!terrain || !tick || terrain.width <= 0 || terrain.height <= 0) return;

  if (cachedSeed !== terrain.areaSeed) {
    cachedSeed = terrain.areaSeed;
    cachedTiles = decodeBase64Bytes(terrain.tilesBase64);
    cachedExploredB64 = null;
    cachedExplored = null;
  }

  if (tick.exploredBase64 && tick.exploredBase64 !== cachedExploredB64) {
    cachedExploredB64 = tick.exploredBase64;
    cachedExplored = decodeBase64Bytes(tick.exploredBase64);
  }

  const scaleX = width / terrain.width;
  const scaleY = height / terrain.height;
  const scale = Math.min(scaleX, scaleY);
  const offX = (width - terrain.width * scale) * 0.5;
  const offY = (height - terrain.height * scale) * 0.5;

  if (cachedTiles) {
    for (let y = 0; y < terrain.height; y++) {
      for (let x = 0; x < terrain.width; x++) {
        const idx = y * terrain.width + x;
        const tile = cachedTiles[idx];
        if (tile === 0) continue;
        const explored = !cachedExplored || isBitSet(cachedExplored, idx);
        if (!explored) continue;

        if (tile === 2 || tile === 6) ctx.fillStyle = "#5c4d3c";
        else if (tile === 3) ctx.fillStyle = "#1f4254";
        else if (tile === 4) ctx.fillStyle = "#9c7b38";
        else if (tile === 5) ctx.fillStyle = tick.isBossDoorLocked ? "#b0282a" : "#2eb08a";
        else ctx.fillStyle = "#363029";

        ctx.fillRect(offX + x * scale, offY + y * scale, Math.max(1, scale), Math.max(1, scale));
      }
    }
  }

  const toMini = (wx: number, wy: number) => ({
    x: offX + (wx - terrain.originX) * scale,
    y: offY + (wy - terrain.originY) * scale,
  });

  if (terrain.exitPortalPosition) {
    const e = toMini(terrain.exitPortalPosition.x, terrain.exitPortalPosition.y);
    ctx.fillStyle = tick.isExitUnlocked ? "#f3df96" : "#d94a2a";
    ctx.fillRect(e.x - 2.5, e.y - 2.5, 5, 5);
  }

  for (const m of tick.monsters) {
    const mp = toMini(m.position.x, m.position.y);
    ctx.fillStyle = m.kind === "Boss" ? "#ff5c3a" : "#b0282a";
    ctx.fillRect(mp.x - (m.kind === "Boss" ? 2.5 : 1.5), mp.y - (m.kind === "Boss" ? 2.5 : 1.5), m.kind === "Boss" ? 5 : 3, m.kind === "Boss" ? 5 : 3);
  }

  for (const o of tick.otherPlayers ?? []) {
    const op = toMini(o.position.x, o.position.y);
    ctx.fillStyle = "#5cc4e8";
    ctx.beginPath();
    ctx.arc(op.x, op.y, 3, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "#ffffff";
    ctx.beginPath();
    ctx.arc(op.x, op.y, 1.1, 0, Math.PI * 2);
    ctx.fill();
  }

  const p = toMini(tick.player.position.x, tick.player.position.y);
  ctx.fillStyle = "#2eb08a";
  ctx.beginPath();
  ctx.arc(p.x, p.y, 3, 0, Math.PI * 2);
  ctx.fill();
}
