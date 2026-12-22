import type { MapTerrainSnapshot, WorldTickSnapshot } from "../api/types";
import { decodeBase64Bytes } from "./render/isoMath";
import { getCanvasTheme } from "./render/themeTokens";

let cachedSeed = -1;
let cachedTiles: Uint8Array | null = null;
let cachedExploredB64: string | null = null;
let cachedExplored: Uint8Array | null = null;
let cachedTerrainCanvas: HTMLCanvasElement | null = null;
let cachedTerrainKey = "";

function isBitSet(bits: Uint8Array | null, idx: number): boolean {
  if (!bits) return false;
  const byteIdx = idx >> 3;
  if (byteIdx >= bits.length) return false;
  return (bits[byteIdx] & (1 << (idx & 7))) !== 0;
}

function drawStaticTerrain(
  ctx: CanvasRenderingContext2D,
  terrain: MapTerrainSnapshot,
  tiles: Uint8Array,
  explored: Uint8Array | null,
  isBossDoorLocked: boolean,
  scale: number,
  offX: number,
  offY: number
): void {
  const theme = getCanvasTheme();
  const cellSize = Math.max(1, scale);
  for (let y = 0; y < terrain.height; y++) {
    for (let x = 0; x < terrain.width; x++) {
      const idx = y * terrain.width + x;
      const tile = tiles[idx];
      if (tile === 0) continue;
      if (explored && !isBitSet(explored, idx)) continue;

      if (tile === 2 || tile === 6) ctx.fillStyle = "#5c4d3c";
      else if (tile === 3) ctx.fillStyle = "#1f4254";
      else if (tile === 4) ctx.fillStyle = "#9c7b38";
      else if (tile === 5) ctx.fillStyle = isBossDoorLocked ? theme.resHealth : theme.beneficialTeal;
      else ctx.fillStyle = "#363029";

      ctx.fillRect(offX + x * scale, offY + y * scale, cellSize, cellSize);
    }
  }
}

export function renderMinimap(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  terrain: MapTerrainSnapshot | null,
  tick: WorldTickSnapshot | null
): void {
  const theme = getCanvasTheme();
  ctx.fillStyle = theme.bgCanvas;
  ctx.fillRect(0, 0, width, height);
  if (!terrain || !tick || terrain.width <= 0 || terrain.height <= 0) return;

  if (cachedSeed !== terrain.areaSeed) {
    cachedSeed = terrain.areaSeed;
    cachedTiles = decodeBase64Bytes(terrain.tilesBase64);
    cachedExploredB64 = null;
    cachedExplored = null;
    cachedTerrainKey = "";
  }

  if (tick.exploredBase64 && tick.exploredBase64 !== cachedExploredB64) {
    cachedExploredB64 = tick.exploredBase64;
    cachedExplored = decodeBase64Bytes(tick.exploredBase64);
    cachedTerrainKey = "";
  }

  const scale = Math.min(width / terrain.width, height / terrain.height);
  const offX = (width - terrain.width * scale) * 0.5;
  const offY = (height - terrain.height * scale) * 0.5;

  if (cachedTiles) {
    const key = `${terrain.areaSeed}|${cachedExploredB64 ?? ""}|${tick.isBossDoorLocked ? 1 : 0}|${width}x${height}`;
    if (typeof document !== "undefined") {
      if (!cachedTerrainCanvas || cachedTerrainKey !== key) {
        const off = cachedTerrainCanvas ?? document.createElement("canvas");
        off.width = width;
        off.height = height;
        const octx = off.getContext("2d");
        if (octx) {
          octx.clearRect(0, 0, width, height);
          drawStaticTerrain(octx, terrain, cachedTiles, cachedExplored, tick.isBossDoorLocked, scale, offX, offY);
          cachedTerrainCanvas = off;
          cachedTerrainKey = key;
        }
      }
      if (cachedTerrainCanvas) {
        ctx.drawImage(cachedTerrainCanvas, 0, 0);
      }
    } else {
      drawStaticTerrain(ctx, terrain, cachedTiles, cachedExplored, tick.isBossDoorLocked, scale, offX, offY);
    }
  }

  const toMini = (wx: number, wy: number) => ({
    x: offX + (wx - terrain.originX) * scale,
    y: offY + (wy - terrain.originY) * scale,
  });

  if (terrain.exitPortalPosition) {
    const e = toMini(terrain.exitPortalPosition.x, terrain.exitPortalPosition.y);
    ctx.fillStyle = tick.isExitUnlocked ? theme.interactableGold : theme.telegraphDanger;
    ctx.fillRect(e.x - 2.5, e.y - 2.5, 5, 5);
  }

  for (const m of tick.monsters) {
    const mp = toMini(m.position.x, m.position.y);
    ctx.fillStyle = m.kind === "Boss" ? "#ff5c3a" : theme.resHealth;
    ctx.fillRect(
      mp.x - (m.kind === "Boss" ? 2.5 : 1.5),
      mp.y - (m.kind === "Boss" ? 2.5 : 1.5),
      m.kind === "Boss" ? 5 : 3,
      m.kind === "Boss" ? 5 : 3
    );
  }

  for (const o of tick.otherPlayers ?? []) {
    const op = toMini(o.position.x, o.position.y);
    ctx.fillStyle = "#5cc4e8";
    ctx.beginPath();
    ctx.arc(op.x, op.y, 3, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = theme.textPrimary;
    ctx.beginPath();
    ctx.arc(op.x, op.y, 1.1, 0, Math.PI * 2);
    ctx.fill();
  }

  const p = toMini(tick.player.position.x, tick.player.position.y);
  ctx.fillStyle = theme.beneficialTeal;
  ctx.beginPath();
  ctx.arc(p.x, p.y, 3, 0, Math.PI * 2);
  ctx.fill();
}
