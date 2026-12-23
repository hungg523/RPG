export interface PixelFrame {
  w: number;
  h: number;
  color: Uint32Array;
  light: Uint32Array;
}

export interface PixelFxMeta {
  size: [number, number];
  origin: [number, number];
  duration: number;
  loop: boolean;
}

export interface PixelFxModule {
  meta: PixelFxMeta;
}

export interface PixelFxInstance {
  readonly t: number;
  update(dt: number): void;
  draw(frame: PixelFrame, layer?: "back" | "front"): void;
}

export function createFrame(w: number, h: number): PixelFrame;
export function clearFrame(frame: PixelFrame): PixelFrame;
export function createFx(mod: PixelFxModule, opts?: Record<string, unknown>): PixelFxInstance;
export function composite(frame: PixelFrame, out: Uint8ClampedArray, bg?: number | null, lightK?: number): void;
