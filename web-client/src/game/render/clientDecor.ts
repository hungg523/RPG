import type { MapTerrainSnapshot, Vec2Dto } from "../../api/types";
import { getCanvasTheme } from "./themeTokens";

export interface ClientDecorItem { x: number; y: number; kind: "tuft" | "rubble" | "bone" | "frost" | "reed" | "moss" | "puddle"; variant: number; }
const cache = new Map<number, ClientDecorItem[]>();
function random(seed: number): () => number { let s = seed | 0; return () => { s = Math.imul(s ^ (s >>> 15), 1 | s); s ^= s + Math.imul(s ^ (s >>> 7), 61 | s); return ((s ^ (s >>> 14)) >>> 0) / 4294967296; }; }
export function getClientDecor(terrain: MapTerrainSnapshot, tiles: Uint8Array | null): ClientDecorItem[] {
  const seed = terrain.areaSeed >>> 0; const found = cache.get(seed); if (found) return found;
  if (!tiles || terrain.width * terrain.height < 10) return [];
  const rand = random(seed ^ 0x51f15e), out: ClientDecorItem[] = [], kinds: ClientDecorItem["kind"][] = ["tuft", "rubble", "bone", "frost", "reed", "moss", "puddle"];
  const target = 60 + Math.floor(rand() * 36), area = terrain.areaId;
  const excluded = [terrain.activeCheckpoint, terrain.exitPortalPosition].filter((p): p is Vec2Dto => !!p);
  const props = terrain.props ?? [];
  for (let i = 0, tries = 0; i < target && tries < target * 20; tries++) {
    const gx = Math.floor(rand() * terrain.width), gy = Math.floor(rand() * terrain.height), tile = tiles[gy * terrain.width + gx];
    if (![1, 3, 9].includes(tile)) continue;
    const x = terrain.originX + gx + .5, y = terrain.originY + gy + .5;
    if (excluded.some((p) => Math.hypot(x - p.x, y - p.y) < 2)) continue;
    if (props.some((p) => Math.hypot(x - p.position.x, y - p.position.y) < .9)) continue;
    const nearWall = [[1,0],[-1,0],[0,1],[0,-1]].some(([dx,dy]) => { const x=gx+dx!, y=gy+dy!; return x>=0&&y>=0&&x<terrain.width&&y<terrain.height&&(tiles[y*terrain.width+x]===2||tiles[y*terrain.width+x]===6); });
    if (rand() > (nearWall ? .7 : .24) && tile !== 3 && tile !== 9) continue;
    const kind: ClientDecorItem["kind"] = tile === 3 ? (rand() < .5 ? "puddle" : "reed") : tile === 9 ? (rand() < .5 ? "puddle" : "reed") : /AR10/.test(area) ? "frost" : /AR12|AR07/.test(area) ? "moss" : kinds[Math.floor(rand()*3)]!;
    out.push({ x: terrain.originX + gx + .2 + rand()*.6, y: terrain.originY + gy + .2 + rand()*.6, kind, variant: Math.floor(rand()*4) }); i++;
  }
  cache.set(seed, out); if (cache.size > 12) cache.delete(cache.keys().next().value!); return out;
}
export function renderClientDecor(ctx: CanvasRenderingContext2D, width: number, height: number, elapsed: number, terrain: MapTerrainSnapshot, tiles: Uint8Array | null, cam: Vec2Dto, zoom: number, w2s: (pt: Vec2Dto, c: Vec2Dto) => Vec2Dto): void {
  const theme = getCanvasTheme();
  for (const d of getClientDecor(terrain, tiles)) { const p=w2s(d,cam); if(p.x < -12 || p.x > width+12 || p.y < -12 || p.y > height+12) continue; ctx.save(); ctx.globalAlpha=.22 + (d.variant%2)*.06; ctx.fillStyle=d.kind==="frost"?theme.frostGlow:d.kind==="moss"?theme.beneficialTeal:d.kind==="puddle"?theme.tileShallowWater:d.kind==="bone"?theme.textMuted:theme.borderSubtle; ctx.beginPath(); if(d.kind==="tuft"||d.kind==="reed"){ctx.moveTo(p.x,p.y);ctx.lineTo(p.x-2*zoom,p.y-5*zoom);ctx.lineTo(p.x+1*zoom,p.y-3*zoom);ctx.lineTo(p.x+3*zoom,p.y-6*zoom);ctx.lineTo(p.x+2*zoom,p.y); }else ctx.ellipse(p.x,p.y, (d.kind==="puddle"?4:2)*zoom, 1.6*zoom, Math.sin(elapsed+d.variant)*.2,0,Math.PI*2); ctx.fill();ctx.restore(); }
}
