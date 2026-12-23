import type { PerfOverlayMode } from "../../game/gameSettings";
import type { PerfSnapshot } from "../../game/perfTelemetry";

interface Props {
  mode: PerfOverlayMode;
  perf: PerfSnapshot;
  perfCanvasRef: React.MutableRefObject<HTMLCanvasElement | null>;
  serverLabel: string;
  onCycleMode: () => void;
}

export function PerfOverlay({ mode, perf, perfCanvasRef, serverLabel, onCycleMode }: Props) {
  if (mode === "off") return null;
  if (mode === "compact") {
    return <button type="button" className="perf-overlay perf-compact tabular" onClick={onCycleMode} title="Cycle Performance Monitor (F1)">{perf.fps} FPS · {perf.frameMs.toFixed(1)} ms · {perf.networkMs} ms</button>;
  }

  const metrics = [
    { label: `CPU: ${perf.renderMs.toFixed(1)} MS`, pct: perf.renderMs / 33.3 * 100, color: "fill-cpu" },
    { label: `MEM: ${perf.memMb !== null ? `${perf.memMb.toFixed(0)} MB` : "N/A"}`, pct: (perf.memMb ?? 0) / 512 * 100, color: "fill-mem" },
    { label: `P95: ${perf.p95FrameMs.toFixed(1)} MS`, pct: perf.p95FrameMs / 50 * 100, color: "fill-p95" },
    { label: `ENT: ${perf.entityCount}`, pct: perf.entityCount / 120 * 100, color: "fill-ent" },
    { label: `NET: ${perf.networkMs} MS`, pct: perf.networkMs / 200 * 100, color: "fill-net" },
    { label: `TICK: ${perf.tickGapMs.toFixed(0)} MS`, pct: perf.tickGapMs / 120 * 100, color: "fill-tick" },
  ];

  return (
    <button type="button" className="perf-panel tabular" onClick={onCycleMode} title="Cycle Performance Monitor (F1)">
      <span className="perf-panel-top">
        <span className="perf-frame-summary"><span className="perf-label">FRAME</span><strong className="perf-frame-ms">{perf.frameMs.toFixed(1)} MS</strong><span className="perf-fps">{perf.fps} FPS</span></span>
        <canvas ref={perfCanvasRef} className="perf-graph-canvas" width={188} height={74} />
      </span>
      <span className="perf-metrics-grid">
        {metrics.map((metric) => <span className="perf-metric-bar" key={metric.color}><span className={`perf-metric-fill ${metric.color}`} style={{ width: `${Math.min(100, metric.pct)}%` }} /><span className="perf-metric-text">{metric.label}</span></span>)}
      </span>
      <span className="perf-footer"><span>SERVER: {serverLabel}</span><span className="perf-hotkey">F1</span></span>
    </button>
  );
}
