import type { Vec2Dto } from "../../api/types";
import { drawPosedSprite, type Pose, type SpriteSource } from "./entityAnimator";

const MAX_PUFFS = 180;
const MAX_GHOSTS = 24;
const GHOST_INTERVAL = 0.055;
const GHOST_LIFE = 0.26;

interface Puff {
  pos: Vec2Dto;
  age: number;
  life: number;
  size: number;
  driftX: number;
  driftY: number;
  rgb: string;
}

export interface GhostFrame {
  pos: Vec2Dto;
  footDy: number;
  sprite: SpriteSource;
  w: number;
  h: number;
  facing: number;
  pose: Pose;
}

interface Ghost extends GhostFrame {
  age: number;
}

const rand = (min: number, max: number) => min + Math.random() * (max - min);

/** Footstep dust and movement afterimages, anchored in world space so they stay put while the camera moves. */
export class MotionFx {
  private readonly puffs: Puff[] = [];
  private readonly ghosts: Ghost[] = [];
  private readonly ghostTimers = new Map<string, number>();

  footstep(pos: Vec2Dto, facing: number, scale: number, rgb: string): void {
    const count = scale > 1.3 ? 5 : 3;
    for (let i = 0; i < count; i++) {
      this.puffs.push({
        pos: { x: pos.x + rand(-0.18, 0.18) * scale, y: pos.y + rand(-0.18, 0.18) * scale },
        age: 0,
        life: rand(0.45, 0.75) * Math.min(1.6, scale),
        size: rand(2.6, 4.4) * scale,
        driftX: -Math.sign(facing || 1) * rand(5, 16) + rand(-6, 6),
        driftY: rand(-9, -3),
        rgb,
      });
    }
    if (this.puffs.length > MAX_PUFFS) this.puffs.splice(0, this.puffs.length - MAX_PUFFS);
  }

  trail(id: string, dt: number, speed: number, frame: GhostFrame): void {
    if (speed < 2.6) {
      this.ghostTimers.delete(id);
      return;
    }
    const t = (this.ghostTimers.get(id) ?? 0) + dt;
    if (t < GHOST_INTERVAL) {
      this.ghostTimers.set(id, t);
      return;
    }
    this.ghostTimers.set(id, 0);
    this.ghosts.push({ ...frame, pos: { ...frame.pos }, pose: { ...frame.pose }, age: 0 });
    if (this.ghosts.length > MAX_GHOSTS) this.ghosts.shift();
  }

  update(dt: number): void {
    for (let i = this.puffs.length - 1; i >= 0; i--) {
      this.puffs[i].age += dt;
      if (this.puffs[i].age >= this.puffs[i].life) this.puffs.splice(i, 1);
    }
    for (let i = this.ghosts.length - 1; i >= 0; i--) {
      this.ghosts[i].age += dt;
      if (this.ghosts[i].age >= GHOST_LIFE) this.ghosts.splice(i, 1);
    }
  }

  drawGround(ctx: CanvasRenderingContext2D, w2s: (pt: Vec2Dto) => Vec2Dto, zoom: number): void {
    if (this.puffs.length === 0) return;
    ctx.save();
    for (const p of this.puffs) {
      const k = p.age / p.life;
      const pt = w2s(p.pos);
      const r = p.size * zoom * (1 + 1.8 * k);
      const x = pt.x + p.driftX * p.age * zoom;
      const y = pt.y + p.driftY * p.age * zoom;
      ctx.globalAlpha = 0.34 * Math.pow(1 - k, 1.6);
      ctx.fillStyle = `rgb(${p.rgb})`;
      ctx.beginPath();
      ctx.ellipse(x, y, r, r * 0.6, 0, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.restore();
  }

  drawGhosts(ctx: CanvasRenderingContext2D, w2s: (pt: Vec2Dto) => Vec2Dto): void {
    for (const g of this.ghosts) {
      const k = g.age / GHOST_LIFE;
      const pt = w2s(g.pos);
      const pose: Pose = { ...g.pose, alpha: 0.32 * (1 - k), flashWhite: 0.35, tintRed: 0, gray: 0.4 };
      drawPosedSprite(ctx, g.sprite, pt.x, pt.y + g.footDy, g.w, g.h, g.facing, pose);
    }
  }
}
