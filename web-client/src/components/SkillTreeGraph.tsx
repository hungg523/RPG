import { useMemo, useRef, useState } from "react";
import { api } from "../api/client";
import type { CatalogResponse, InventoryAndBuildSnapshot } from "../api/types";

type Passive = CatalogResponse["passiveNodes"][number];
type Fishbone = CatalogResponse["fishboneNodes"][number];

export function PassiveTreeGraph({
  nodes,
  allocatedIds,
  unspentPoints,
  busy,
  onAllocate,
}: {
  nodes: Passive[];
  allocatedIds: string[];
  unspentPoints: number;
  busy: boolean;
  onAllocate: (id: string) => void;
}) {
  const [selected, setSelected] = useState<string | null>(null);
  const [zoom, setZoom] = useState(1);
  const [pan, setPan] = useState({ x: 30, y: 30 });
  const drag = useRef<{ x: number; y: number; px: number; py: number } | null>(null);
  const allocated = new Set(allocatedIds);

  const positions = useMemo(() => {
    const branchIds = [...new Set(nodes.map((n) => n.branch))];
    return Object.fromEntries(
      nodes.map((n) => [
        n.id,
        {
          x: n.uiX ?? 90 + Math.max(0, branchIds.indexOf(n.branch)) * 190,
          y:
            n.uiY ??
            55 +
              nodes
                .filter((x) => x.branch === n.branch)
                .sort((a, b) => a.id.localeCompare(b.id))
                .findIndex((x) => x.id === n.id) *
                92,
        },
      ])
    ) as Record<string, { x: number; y: number }>;
  }, [nodes]);

  const selectedNode = nodes.find((n) => n.id === selected);

  return (
    <section>
      <div style={{ display: "flex", gap: 4, justifyContent: "flex-end" }}>
        <button className="btn" type="button" onClick={() => setZoom((z) => Math.max(0.5, z - 0.15))}>
          −
        </button>
        <button className="btn" type="button" onClick={() => setZoom((z) => Math.min(2, z + 0.15))}>
          +
        </button>
        <button
          className="btn"
          type="button"
          onClick={() => {
            setZoom(1);
            setPan({ x: 30, y: 30 });
          }}
        >
          Reset
        </button>
      </div>
      <svg
        viewBox="0 0 720 420"
        style={{ width: "100%", height: 360, touchAction: "none", cursor: "grab" }}
        onWheel={(e) => {
          e.preventDefault();
          setZoom((z) => Math.max(0.5, Math.min(2, z + (e.deltaY < 0 ? 0.08 : -0.08))));
        }}
        onPointerDown={(e) => {
          drag.current = { x: e.clientX, y: e.clientY, px: pan.x, py: pan.y };
          e.currentTarget.setPointerCapture(e.pointerId);
        }}
        onPointerMove={(e) => {
          if (drag.current) {
            setPan({
              x: drag.current.px + e.clientX - drag.current.x,
              y: drag.current.py + e.clientY - drag.current.y,
            });
          }
        }}
        onPointerUp={() => {
          drag.current = null;
        }}
      >
        <g transform={`translate(${pan.x} ${pan.y}) scale(${zoom})`}>
          {nodes.map((n) => {
            const p = positions[n.id];
            const parent = positions[n.prerequisiteNodeId];
            return parent ? (
              <line
                key={`edge-${n.id}`}
                x1={parent.x}
                y1={parent.y}
                x2={p.x}
                y2={p.y}
                stroke={
                  allocated.has(n.id) && allocated.has(n.prerequisiteNodeId)
                    ? "var(--border-gold)"
                    : "var(--border-subtle)"
                }
                strokeWidth="2"
              />
            ) : null;
          })}
          {nodes.flatMap((n) =>
            n.alternativeNodes.map((id) => {
              const a = positions[n.id];
              const b = positions[id];
              return b && n.id < id ? (
                <line
                  key={`alt-${n.id}-${id}`}
                  x1={a.x}
                  y1={a.y}
                  x2={b.x}
                  y2={b.y}
                  stroke="var(--text-danger)"
                  strokeDasharray="5 4"
                />
              ) : null;
            })
          )}
          {nodes.map((n) => {
            const p = positions[n.id];
            const on = allocated.has(n.id);
            return (
              <g key={n.id} onClick={() => setSelected(n.id)} style={{ cursor: "pointer" }}>
                <title>{n.name}</title>
                {n.isKeystone ? (
                  <polygon
                    points={`${p.x},${p.y - 15} ${p.x + 15},${p.y} ${p.x},${p.y + 15} ${p.x - 15},${p.y}`}
                    fill={on ? "var(--border-gold)" : "var(--bg-surface)"}
                    stroke="var(--border-gold)"
                  />
                ) : (
                  <circle
                    cx={p.x}
                    cy={p.y}
                    r="11"
                    fill={on ? "var(--border-gold)" : "var(--bg-surface)"}
                    stroke="var(--border-gold)"
                    strokeWidth="2"
                  />
                )}
              </g>
            );
          })}
        </g>
      </svg>
      <div className="panel" style={{ padding: 8 }}>
        {selectedNode ? (
          <>
            <strong>{selectedNode.name}</strong>{" "}
            <span className="muted">
              {selectedNode.branch} · {selectedNode.description}
            </span>
            <div style={{ marginTop: 6 }}>
              <button
                className="btn btn-primary"
                type="button"
                disabled={busy || allocated.has(selectedNode.id) || unspentPoints < 1}
                onClick={() => onAllocate(selectedNode.id)}
              >
                {allocated.has(selectedNode.id) ? "Allocated" : "Allocate"}
              </button>
            </div>
          </>
        ) : (
          <span className="muted">Select a node to inspect it.</span>
        )}
      </div>
    </section>
  );
}

export function FishboneTreeGraph({
  nodes,
  ranks,
  busy,
  onRankUp,
  onRefund,
}: {
  nodes: Fishbone[];
  ranks: Record<string, number>;
  busy: boolean;
  onRankUp: (id: string) => void;
  onRefund: (id: string) => void;
}) {
  const cores = [...new Set(nodes.map((n) => n.coreSkillId))];
  const [core, setCore] = useState(cores[0] ?? "");
  const activeCore = cores.includes(core) ? core : cores[0];
  const visible = nodes
    .filter((n) => n.coreSkillId === activeCore)
    .sort((a, b) => a.columnIndex - b.columnIndex || a.lane.localeCompare(b.lane));

  return (
    <section>
      <div style={{ display: "flex", gap: 4, flexWrap: "wrap" }}>
        {cores.map((id) => (
          <button
            type="button"
            className={`btn ${id === activeCore ? "btn-primary" : ""}`}
            key={id}
            onClick={() => setCore(id)}
          >
            {id}
          </button>
        ))}
      </div>
      <div style={{ overflowX: "auto", marginTop: 8 }}>
        <div
          style={{
            display: "grid",
            gridTemplateColumns: `repeat(${Math.max(1, ...visible.map((n) => n.columnIndex + 1))}, minmax(150px, 1fr))`,
            minWidth: 480,
            gap: 6,
          }}
        >
          {(["UpperBranch", "CenterTrunk", "LowerBranch"] as const).map((lane) => (
            <div key={lane} style={{ display: "contents" }}>
              {visible.map((n) =>
                n.lane === lane ? (
                  <article
                    className={`node-card ${(ranks[n.id] ?? 0) > 0 ? "allocated" : ""}`}
                    key={n.id}
                    style={{
                      gridColumn: n.columnIndex + 1,
                      gridRow: lane === "UpperBranch" ? 1 : lane === "CenterTrunk" ? 2 : 3,
                    }}
                  >
                    <strong>{n.name}</strong>
                    <div className="muted">{n.description}</div>
                    <span className="badge tabular" style={{ fontVariantNumeric: "tabular-nums" }}>
                      {ranks[n.id] ?? 0}/{n.maxRank}
                    </span>
                    <div style={{ display: "flex", gap: 4, marginTop: 4 }}>
                      <button
                        className="btn btn-primary"
                        type="button"
                        disabled={busy || (ranks[n.id] ?? 0) >= n.maxRank}
                        onClick={() => onRankUp(n.id)}
                      >
                        Rank Up
                      </button>
                      <button
                        className="btn"
                        type="button"
                        disabled={busy || !(ranks[n.id] ?? 0)}
                        onClick={() => onRefund(n.id)}
                      >
                        Refund
                      </button>
                    </div>
                  </article>
                ) : null
              )}
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

export function SkillBarCustomizer({
  instanceId,
  build,
  catalog,
  busy,
  onBuildUpdated,
  onError,
}: {
  instanceId: string;
  build: InventoryAndBuildSnapshot;
  catalog: CatalogResponse;
  busy: boolean;
  onBuildUpdated: (build: InventoryAndBuildSnapshot, toast: string) => void;
  onError: (message: string) => void;
}) {
  const [drafts, setDrafts] = useState<Record<number, { skill: string; supports: string[] }>>({});
  const update = (slot: number, value: { skill: string; supports: string[] }) =>
    setDrafts((d) => ({ ...d, [slot]: value }));

  return (
    <div style={{ display: "grid", gap: 8 }}>
      {[1, 2, 3, 4].map((slot) => {
        const saved = build.skillBar.find((s) => s.slotIndex === slot);
        const draft = drafts[slot] ?? { skill: saved?.skillId ?? "", supports: saved?.supportIds ?? [] };
        return (
          <article className="node-card" key={slot}>
            <strong>Slot {slot}</strong>
            <select
              value={draft.skill}
              disabled={busy}
              onChange={(e) => update(slot, { ...draft, skill: e.target.value })}
            >
              <option value="">Choose skill</option>
              {catalog.skills
                .filter((s) => build.unlockedSkillIds.includes(s.id))
                .map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name}
                  </option>
                ))}
            </select>
            <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
              {catalog.supports
                .filter((s) => build.unlockedSupportIds.includes(s.id))
                .map((s) => (
                  <label key={s.id}>
                    <input
                      type="checkbox"
                      checked={draft.supports.includes(s.id)}
                      disabled={busy || (!draft.supports.includes(s.id) && draft.supports.length >= 3)}
                      onChange={(e) =>
                        update(slot, {
                          ...draft,
                          supports: e.target.checked
                            ? [...draft.supports, s.id]
                            : draft.supports.filter((id) => id !== s.id),
                        })
                      }
                    />
                    {s.name}
                  </label>
                ))}
            </div>
            <button
              className="btn btn-primary"
              type="button"
              disabled={busy || !draft.skill}
              onClick={() =>
                void api
                  .assignSkillSlot(instanceId, slot, draft.skill, draft.supports)
                  .then((r) => onBuildUpdated(r.build, r.message))
                  .catch((e: unknown) => onError(e instanceof Error ? e.message : "Unable to save skill slot."))
              }
            >
              Save Slot
            </button>
          </article>
        );
      })}
    </div>
  );
}
