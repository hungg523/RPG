import type { Vec2Dto } from "../../api/types";
import {
  clearFrame,
  composite,
  createFrame,
  createFx,
  type PixelFrame,
  type PixelFxInstance,
  type PixelFxModule,
} from "../../vendor/pixelfx/core/index.js";
import * as portal from "../../vendor/pixelfx/fx/arcane/portal.js";
import * as critHit from "../../vendor/pixelfx/fx/impacts/crit-hit.js";

interface Instance {
  fx: PixelFxInstance;
  mod: PixelFxModule;
  frame: PixelFrame;
  image: ImageData;
  canvas: HTMLCanvasElement;
  world: Vec2Dto;
}

const MAX_ONE_SHOTS = 6;

/** pixelfx effects rendered at native pixel size into offscreen canvases, blitted with nearest-neighbour. */
class PixelFxLayer {
  private oneShots: Instance[] = [];
  private loops = new Map<string, Instance>();

  private make(mod: PixelFxModule, world: Vec2Dto, opts: Record<string, unknown> = {}): Instance {
    const [w, h] = mod.meta.size;
    const [ox, oy] = mod.meta.origin;
    const canvas = document.createElement("canvas");
    canvas.width = w;
    canvas.height = h;
    return {
      fx: createFx(mod, { ...opts, x: ox, y: oy }),
      mod,
      frame: createFrame(w, h),
      image: new ImageData(w, h),
      canvas,
      world: { ...world },
    };
  }

  crit(world: Vec2Dto, aimRight: boolean): void {
    if (this.oneShots.length >= MAX_ONE_SHOTS) this.oneShots.shift();
    this.oneShots.push(this.make(critHit, world, { flip: !aimRight, seed: Math.floor(Math.random() * 1000) }));
  }

  /** Keeps a looping effect alive at `world` while called each frame with a position; `null` removes it. */
  loop(key: "portal", world: Vec2Dto | null): void {
    const cur = this.loops.get(key);
    if (!world) {
      this.loops.delete(key);
      return;
    }
    if (cur && Math.hypot(cur.world.x - world.x, cur.world.y - world.y) < 0.01) return;
    this.loops.set(key, this.make(portal, world));
  }

  reset(): void {
    this.oneShots = [];
    this.loops.clear();
  }

  update(dt: number): void {
    for (const i of this.oneShots) i.fx.update(dt);
    this.oneShots = this.oneShots.filter((i) => i.fx.t < i.mod.meta.duration);
    for (const i of this.loops.values()) i.fx.update(dt);
  }

  /** `ground` = looping world fixtures (drawn under actors), `overlay` = one-shot hits (drawn on top). */
  draw(ctx: CanvasRenderingContext2D, w2s: (p: Vec2Dto) => Vec2Dto, zoom: number, layer: "ground" | "overlay"): void {
    const list = layer === "ground" ? [...this.loops.values()] : this.oneShots;
    if (list.length === 0) return;
    const scale = Math.max(1, Math.round(zoom));
    const prev = ctx.imageSmoothingEnabled;
    ctx.imageSmoothingEnabled = false;
    for (const i of list) {
      clearFrame(i.frame);
      i.fx.draw(i.frame, "back");
      i.fx.draw(i.frame, "front");
      composite(i.frame, i.image.data, null);
      i.canvas.getContext("2d")!.putImageData(i.image, 0, 0);
      const [w, h] = i.mod.meta.size;
      const [ox, oy] = i.mod.meta.origin;
      const pt = w2s(i.world);
      ctx.drawImage(i.canvas, Math.round(pt.x - ox * scale), Math.round(pt.y - oy * scale), w * scale, h * scale);
    }
    ctx.imageSmoothingEnabled = prev;
  }
}

export const pixelFx = new PixelFxLayer();
