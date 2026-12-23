import { getCanvasTheme } from "./render/themeTokens";

export interface PerfSnapshot {
  fps: number;
  frameMs: number;
  p95FrameMs: number;
  renderMs: number;
  networkMs: number;
  tickGapMs: number;
  memMb: number | null;
  entityCount: number;
}

export const EMPTY_PERF_SNAPSHOT: PerfSnapshot = {
  fps: 0, frameMs: 0, p95FrameMs: 0, renderMs: 0, networkMs: 0, tickGapMs: 0, memMb: null, entityCount: 0,
};

const CAPACITY = 120;

export class PerfTelemetryCollector {
  private readonly frameMs = new Float32Array(CAPACITY);
  private readonly renderMs = new Float32Array(CAPACITY);
  private readonly networkMs = new Float32Array(CAPACITY);
  private readonly tickGapMs = new Float32Array(CAPACITY);
  private readonly scratch = new Float32Array(CAPACITY);
  head = 0;
  count = 0;
  emaFrameMs = 0;
  lastEntityCount = 0;

  push(frameMs: number, renderMs: number, networkMs: number, tickGapMs: number, entityCount: number): void {
    const frame = Math.min(250, Math.max(0.1, Number.isFinite(frameMs) ? frameMs : 0.1));
    const render = Math.max(0, Number.isFinite(renderMs) ? renderMs : 0);
    const network = Math.max(0, Number.isFinite(networkMs) ? networkMs : 0);
    const tick = Math.max(0, Number.isFinite(tickGapMs) ? tickGapMs : 0);
    this.emaFrameMs = this.count === 0 ? frame : this.emaFrameMs * 0.85 + frame * 0.15;
    this.frameMs[this.head] = frame;
    this.renderMs[this.head] = render;
    this.networkMs[this.head] = network;
    this.tickGapMs[this.head] = tick;
    this.head = (this.head + 1) % CAPACITY;
    this.count = Math.min(CAPACITY, this.count + 1);
    this.lastEntityCount = Number.isFinite(entityCount) ? Math.max(0, Math.round(entityCount)) : 0;
  }

  getSeriesCount(): number { return this.count; }

  getSampleAt(oldestOffset: number): { frameMs: number; renderMs: number; networkMs: number; tickGapMs: number } {
    const index = (this.head - this.count + oldestOffset + CAPACITY) % CAPACITY;
    return { frameMs: this.frameMs[index], renderMs: this.renderMs[index], networkMs: this.networkMs[index], tickGapMs: this.tickGapMs[index] };
  }

  getSeriesValue(oldestOffset: number, series: "frameMs" | "renderMs" | "networkMs" | "tickGapMs"): number {
    const index = (this.head - this.count + oldestOffset + CAPACITY) % CAPACITY;
    return this[series][index];
  }

  getSnapshot(): PerfSnapshot {
    if (this.count === 0) return EMPTY_PERF_SNAPSHOT;
    for (let i = 0; i < this.count; i++) this.scratch[i] = this.frameMs[(this.head - this.count + i + CAPACITY) % CAPACITY];
    this.scratch.subarray(0, this.count).sort();
    const latest = (this.head - 1 + CAPACITY) % CAPACITY;
    let memMb: number | null = null;
    if (typeof performance !== "undefined") {
      const perfMemory = performance as Performance & { memory?: { usedJSHeapSize: number } };
      if (perfMemory.memory && Number.isFinite(perfMemory.memory.usedJSHeapSize)) memMb = perfMemory.memory.usedJSHeapSize / 1048576;
    }
    return {
      fps: this.emaFrameMs > 0 ? Math.min(500, Math.round(1000 / this.emaFrameMs)) : 0,
      frameMs: this.frameMs[latest],
      p95FrameMs: this.scratch[Math.min(this.count - 1, Math.floor(this.count * 0.95))],
      renderMs: this.renderMs[latest], networkMs: this.networkMs[latest], tickGapMs: this.tickGapMs[latest], memMb,
      entityCount: this.lastEntityCount,
    };
  }

  reset(): void {
    this.head = 0; this.count = 0; this.emaFrameMs = 0; this.lastEntityCount = 0;
    this.frameMs.fill(0); this.renderMs.fill(0); this.networkMs.fill(0); this.tickGapMs.fill(0); this.scratch.fill(0);
  }
}

export function renderPerfGraph(ctx: CanvasRenderingContext2D, width: number, height: number, collector: PerfTelemetryCollector): void {
  const theme = getCanvasTheme();
  ctx.clearRect(0, 0, width, height);
  ctx.fillStyle = theme.bgCanvas;
  ctx.globalAlpha = 0.72;
  ctx.fillRect(0, 0, width, height);
  ctx.globalAlpha = 1;
  let peak = 35;
  const count = collector.getSeriesCount();
  for (let i = 0; i < count; i++) {
    peak = Math.max(peak, collector.getSeriesValue(i, "frameMs"), collector.getSeriesValue(i, "renderMs"), collector.getSeriesValue(i, "networkMs"), collector.getSeriesValue(i, "tickGapMs"));
  }
  const maxMs = Math.max(35, Math.min(200, Math.ceil((peak * 1.15) / 10) * 10));
  for (const ms of [8.3, 16.7, 33.3]) {
    const y = height - (ms / maxMs) * height;
    ctx.beginPath(); ctx.globalAlpha = 0.45; ctx.strokeStyle = theme.borderSubtle; ctx.lineWidth = 1;
    ctx.setLineDash([3, 3]); ctx.moveTo(0, y); ctx.lineTo(width, y); ctx.stroke();
  }
  ctx.setLineDash([]); ctx.globalAlpha = 1;
  const stepX = width / Math.max(1, CAPACITY - 1);
  const startX = width - (count > 0 ? (count - 1) * stepX : 0);
  const lines = [
    [theme.textPrimary, 1.5, "frameMs"], [theme.telegraphDanger, 1.25, "renderMs"],
    [theme.damageAcid, 1.1, "networkMs"], [theme.resEs, 1.1, "tickGapMs"],
  ] as const;
  for (const [color, lineWidth, key] of lines) {
    ctx.beginPath(); ctx.strokeStyle = color; ctx.lineWidth = lineWidth;
    for (let i = 0; i < count; i++) {
      const y = height - (collector.getSeriesValue(i, key) / maxMs) * height;
      if (i === 0) ctx.moveTo(startX, y); else ctx.lineTo(startX + i * stepX, y);
    }
    if (count) ctx.stroke();
  }
}
